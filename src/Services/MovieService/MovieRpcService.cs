using Microsoft.EntityFrameworkCore;
using MovieRating.Common.Rpc;
using MovieRating.Common.Rpc.Contracts.MovieContracts;
using MovieRating.Common.Rpc.Models;
using MovieRating.Data;
using MovieRating.Data.Entities;
using System.Net;

namespace MovieRating.MovieService;

public sealed class MovieRpcService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<MovieRpcService> _logger;
    private readonly TcpRpcServer _server;

    public MovieRpcService(IServiceProvider services, ILogger<MovieRpcService> logger, IConfiguration configuration)
    {
        _services = services;
        _logger = logger;

        var port = configuration.GetValue<int>("ServicePort");
        if (port == 0) port = 7002; // Порт для MovieService

        _server = new TcpRpcServer(new IPEndPoint(IPAddress.Any, port));
        RegisterHandlers();
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MovieService TCP RPC starting on port {Port}...", ((System.Net.IPEndPoint)_server.GetType().GetField("_listener", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_server)).Port);
        return _server.StartAsync(stoppingToken);
    }

    private void RegisterHandlers()
    {
        // MOVIES

        _server.Register<CreateMovieRequest>("movies.create", async (req, ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Title))
                throw new RpcException("VALIDATION", "Title is required.");

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var movie = new Movie
            {
                Title = req.Title.Trim(),
                Description = req.Description?.Trim() ?? "",
                ReleaseYear = req.ReleaseYear,
                DirectorName = req.DirectorName?.Trim() ?? "",
                CreatedAt = DateTime.UtcNow
            };

            db.Movies.Add(movie);
            await db.SaveChangesAsync(ct);
            return MapMovie(movie, new List<string>());
        });

        _server.Register<GetMovieRequest>("movies.get", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var movie = await db.Movies
                .Include(m => m.MovieGenres).ThenInclude(mg => mg.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == req.Id, ct);

            if (movie is null) throw new RpcException("NOT_FOUND", "Movie not found.");

            return MapMovie(movie, movie.MovieGenres.Select(mg => mg.Genre.Name).ToList());
        });

        _server.Register<ListMoviesRequest>("movies.list", async (req, ct) =>
        {
            var page = req.Page <= 0 ? 1 : req.Page;
            var pageSize = req.PageSize <= 0 ? 50 : Math.Min(req.PageSize, 200);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var movies = await db.Movies
                .Include(m => m.MovieGenres).ThenInclude(mg => mg.Genre)
                .AsNoTracking()
                .OrderByDescending(m => m.ReleaseYear).ThenBy(m => m.Title)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return movies.Select(m => MapMovie(m, m.MovieGenres.Select(mg => mg.Genre.Name).ToList())).ToList();
        });

        _server.Register<UpdateMovieRequest>("movies.update", async (req, ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Title))
                throw new RpcException("VALIDATION", "Title is required.");

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var movie = await db.Movies.FirstOrDefaultAsync(m => m.Id == req.Id, ct);
            if (movie is null) throw new RpcException("NOT_FOUND", "Movie not found.");

            movie.Title = req.Title.Trim();
            movie.Description = req.Description?.Trim() ?? "";
            movie.ReleaseYear = req.ReleaseYear;
            movie.DirectorName = req.DirectorName?.Trim() ?? "";

            await db.SaveChangesAsync(ct);

            return MapMovie(movie, new List<string>());
        });

        _server.Register<DeleteMovieRequest>("movies.delete", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var movie = await db.Movies.FirstOrDefaultAsync(m => m.Id == req.Id, ct);
            if (movie is null) throw new RpcException("NOT_FOUND", "Movie not found.");

            db.Movies.Remove(movie);
            await db.SaveChangesAsync(ct);
            return new { success = true };
        });

        // GENRES

        _server.Register<CreateGenreRequest>("genres.create", async (req, ct) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                throw new RpcException("VALIDATION", "Genre name is required.");

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (await db.Genres.AnyAsync(g => g.Name == req.Name.Trim(), ct))
                throw new RpcException("CONFLICT", "Genre already exists.");

            var genre = new Genre { Name = req.Name.Trim() };
            db.Genres.Add(genre);
            await db.SaveChangesAsync(ct);
            return new GenreDto { Id = genre.Id, Name = genre.Name };
        });

        _server.Register<EmptyRequest>("genres.list", async (_, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var genres = await db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync(ct);
            return genres.Select(g => new GenreDto { Id = g.Id, Name = g.Name }).ToList();
        });

        _server.Register<DeleteGenreRequest>("genres.delete", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var genre = await db.Genres.FirstOrDefaultAsync(g => g.Id == req.Id, ct);
            if (genre is null) throw new RpcException("NOT_FOUND", "Genre not found.");

            db.Genres.Remove(genre);
            await db.SaveChangesAsync(ct);
            return new { success = true };
        });

        // MOVIE <-> GENRE LINK 

        _server.Register<AddMovieGenreRequest>("movies.addGenre", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var exists = await db.MovieGenres.AnyAsync(mg => mg.MovieId == req.MovieId && mg.GenreId == req.GenreId, ct);
            if (exists) return new { success = true };

            if (!await db.Movies.AnyAsync(m => m.Id == req.MovieId, ct))
                throw new RpcException("NOT_FOUND", "Movie not found.");
            if (!await db.Genres.AnyAsync(g => g.Id == req.GenreId, ct))
                throw new RpcException("NOT_FOUND", "Genre not found.");

            db.MovieGenres.Add(new MovieGenre { MovieId = req.MovieId, GenreId = req.GenreId });
            await db.SaveChangesAsync(ct);
            return new { success = true };
        });

        _server.Register<RemoveMovieGenreRequest>("movies.removeGenre", async (req, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var link = await db.MovieGenres.FirstOrDefaultAsync(mg => mg.MovieId == req.MovieId && mg.GenreId == req.GenreId, ct);
            if (link is null) return new { success = true };

            db.MovieGenres.Remove(link);
            await db.SaveChangesAsync(ct);
            return new { success = true };
        });
    }

    private static MovieDto MapMovie(Movie movie, List<string> genres)
    {
        return new MovieDto
        {
            Id = movie.Id,
            Title = movie.Title,
            Description = movie.Description,
            ReleaseYear = movie.ReleaseYear,
            DirectorName = movie.DirectorName,
            CreatedAt = movie.CreatedAt,
            Genres = genres
        };
    }
}