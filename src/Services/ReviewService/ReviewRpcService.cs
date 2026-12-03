using Microsoft.EntityFrameworkCore;
using MovieRating.Common.Rpc;
using MovieRating.Common.Rpc.Contracts.ReviewContracts;
using MovieRating.Common.Rpc.Models;
using MovieRating.Data;
using MovieRating.Data.Entities;
using System.Net;

namespace MovieRating.ReviewService;

public sealed class ReviewRpcService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ReviewRpcService> _logger;
    private readonly TcpRpcServer _server;

    public ReviewRpcService(IServiceProvider services, ILogger<ReviewRpcService> logger, IConfiguration configuration)
    {
        _services = services;
        _logger = logger;

        var port = configuration.GetValue<int>("ServicePort");
        if (port == 0) port = 7003; // Порт для ReviewService

        _server = new TcpRpcServer(new IPEndPoint(IPAddress.Any, port));
        RegisterHandlers();
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ReviewService TCP RPC starting on port 7003...");
        return _server.StartAsync(stoppingToken);
    }

    private void RegisterHandlers()
    {
        // REVIEWS CRUD

        _server.Register<CreateReviewRequest>("reviews.create", async (req, ct) =>
        {
            if (req.Score < 1 || req.Score > 5)
                throw new RpcException("VALIDATION", "Score must be between 1 and 5.");

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (!await db.Movies.AnyAsync(m => m.Id == req.MovieId, ct))
                throw new RpcException("NOT_FOUND", "Movie not found.");

            if (!await db.Users.AnyAsync(u => u.Id == req.UserId, ct))
                throw new RpcException("NOT_FOUND", "User not found.");

            var review = new Review
            {
                MovieId = req.MovieId,
                UserId = req.UserId,
                Score = req.Score,
                Comment = req.Comment?.Trim() ?? "",
                CreatedAt = DateTime.UtcNow
            };

            db.Reviews.Add(review);
            await db.SaveChangesAsync(ct);
            return MapReview(review);
        });

        _server.Register<GetReviewRequest>("reviews.get", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var review = await db.Reviews.AsNoTracking().FirstOrDefaultAsync(r => r.Id == req.Id, ct);
            if (review is null) throw new RpcException("NOT_FOUND", "Review not found.");

            return MapReview(review);
        });

        _server.Register<ListReviewsRequest>("reviews.list", async (req, ct) =>
        {
            var page = req.Page <= 0 ? 1 : req.Page;
            var pageSize = req.PageSize <= 0 ? 50 : Math.Min(req.PageSize, 200);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var query = db.Reviews.AsNoTracking().AsQueryable();

            if (req.MovieId.HasValue)
                query = query.Where(r => r.MovieId == req.MovieId.Value);

            if (req.UserId.HasValue)
                query = query.Where(r => r.UserId == req.UserId.Value);

            var reviews = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return reviews.Select(MapReview).ToList();
        });

        _server.Register<UpdateReviewRequest>("reviews.update", async (req, ct) =>
        {
            if (req.Score < 1 || req.Score > 5)
                throw new RpcException("VALIDATION", "Score must be between 1 and 5.");

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == req.Id, ct);
            if (review is null) throw new RpcException("NOT_FOUND", "Review not found.");

            review.Score = req.Score;
            review.Comment = req.Comment?.Trim() ?? "";

            await db.SaveChangesAsync(ct);
            return MapReview(review);
        });

        _server.Register<DeleteReviewRequest>("reviews.delete", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var review = await db.Reviews.FirstOrDefaultAsync(r => r.Id == req.Id, ct);
            if (review is null) throw new RpcException("NOT_FOUND", "Review not found.");

            db.Reviews.Remove(review);
            await db.SaveChangesAsync(ct);
            return new { success = true };
        });

        // ANALYTICS (5 агрегатов)

        // 1. Средняя оценка конкретного фильма
        _server.Register<GetMovieRatingRequest>("analytics.movieRating", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var stats = await db.Reviews
                .Where(r => r.MovieId == req.MovieId)
                .GroupBy(r => r.MovieId)
                .Select(g => new MovieRatingDto
                {
                    MovieId = g.Key,
                    AverageScore = g.Average(x => x.Score),
                    ReviewsCount = g.Count()
                })
                .FirstOrDefaultAsync(ct);

            if (stats is null)
            {
                return new MovieRatingDto
                {
                    MovieId = req.MovieId,
                    AverageScore = 0,
                    ReviewsCount = 0
                };
            }

            return stats;
        });

        // 2. Топ фильмов по среднему рейтингу
        _server.Register<TopMoviesRequest>("analytics.topMovies", async (req, ct) =>
        {
            var limit = req.Limit <= 0 ? 10 : Math.Min(req.Limit, 100);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var top = await db.Reviews
                .GroupBy(r => r.MovieId)
                .Select(g => new TopMovieDto
                {
                    MovieId = g.Key,
                    AverageScore = g.Average(x => x.Score),
                    ReviewsCount = g.Count()
                })
                .OrderByDescending(x => x.AverageScore)
                .ThenByDescending(x => x.ReviewsCount)
                .Take(limit)
                .ToListAsync(ct);

            return top;
        });

        // 3. Топ пользователей по количеству отзывов
        _server.Register<TopReviewersRequest>("analytics.topReviewers", async (req, ct) =>
        {
            var limit = req.Limit <= 0 ? 10 : Math.Min(req.Limit, 100);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var top = await db.Reviews
                .GroupBy(r => r.UserId)
                .Select(g => new TopReviewerDto
                {
                    UserId = g.Key,
                    ReviewsCount = g.Count()
                })
                .OrderByDescending(x => x.ReviewsCount)
                .Take(limit)
                .ToListAsync(ct);

            return top;
        });

        // 4. Активность по месяцам
        _server.Register<MonthlyActivityRequest>("analytics.monthlyActivity", async (req, ct) =>
        {
            var limit = req.Limit <= 0 ? 12 : Math.Min(req.Limit, 36);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var activity = await db.Reviews
                .GroupBy(r => new { r.CreatedAt.Year, r.CreatedAt.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    ReviewsCount = g.Count(),
                    AverageScore = g.Average(x => x.Score)
                })
                .OrderByDescending(x => x.Year)
                .ThenByDescending(x => x.Month)
                .Take(limit)
                .ToListAsync(ct);

            return activity.Select(x => new MonthlyActivityDto
            {
                Month = $"{x.Year:D4}-{x.Month:D2}",
                ReviewsCount = x.ReviewsCount,
                AverageScore = x.AverageScore
            }).ToList();
        });

        // 5. Распределение оценок (сколько оценок 1, 2, 3, 4, 5)
        _server.Register<EmptyRequest>("analytics.ratingDistribution", async (_, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var distribution = await db.Reviews
                .GroupBy(r => r.Score)
                .Select(g => new { Score = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            // Гарантируем, что все оценки от 1 до 5 присутствуют в ответе
            var result = new List<RatingDistributionDto>();
            for (int score = 1; score <= 5; score++)
            {
                var item = distribution.FirstOrDefault(x => x.Score == score);
                result.Add(new RatingDistributionDto
                {
                    Score = score,
                    Count = item?.Count ?? 0
                });
            }

            return result;
        });
    }

    private static ReviewDto MapReview(Review review)
    {
        return new ReviewDto
        {
            Id = review.Id,
            MovieId = review.MovieId,
            UserId = review.UserId,
            Score = review.Score,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }
}