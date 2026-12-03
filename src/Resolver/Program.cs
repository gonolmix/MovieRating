using MovieRating.Common.Rpc;
using MovieRating.Common.Rpc.Contracts.MovieContracts;
using MovieRating.Common.Rpc.Contracts.ReviewContracts;
using MovieRating.Common.Rpc.Contracts.UserContracts;
using MovieRating.Common.Rpc.Models;
using MovieRating.Resolver;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<ServiceClients>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();
app.UseCors();

var clients = app.Services.GetRequiredService<ServiceClients>();


static async Task<IResult> Rpc(Func<Task<IResult>> action)
{
    try
    {
        return await action();
    }
    catch (RpcException ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: MapErrorCodeToStatus(ex.Code),
            title: ex.Code);
    }
    catch (Exception ex)
    {
        return Results.Problem(
            detail: ex.Message,
            statusCode: StatusCodes.Status500InternalServerError,
            title: "INTERNAL");
    }
}

static int MapErrorCodeToStatus(string code) => code switch
{
    "VALIDATION" => StatusCodes.Status400BadRequest,
    "NOT_FOUND" => StatusCodes.Status404NotFound,
    "CONFLICT" => StatusCodes.Status409Conflict,
    _ => StatusCodes.Status500InternalServerError
};

// USERS

app.MapPost("/api/users", (CreateUserRequest request) => Rpc(async () =>
{
    var result = await clients.Users.CallAsync<CreateUserRequest, UserDto>("users.create", request);
    return Results.Created($"/api/users/{result!.Id}", result);
}));

app.MapGet("/api/users/{id:int}", (int id) => Rpc(async () =>
{
    var result = await clients.Users.CallAsync<GetUserRequest, UserDto>(
        "users.get", new GetUserRequest { Id = id });
    return Results.Ok(result);
}));

app.MapGet("/api/users", (int? page, int? pageSize) => Rpc(async () =>
{
    var request = new ListUsersRequest { Page = page ?? 1, PageSize = pageSize ?? 50 };
    var result = await clients.Users.CallAsync<ListUsersRequest, List<UserDto>>("users.list", request);
    return Results.Ok(result);
}));

app.MapPut("/api/users/{id:int}", (int id, UpdateUserRequest request) => Rpc(async () =>
{
    request.Id = id;
    var result = await clients.Users.CallAsync<UpdateUserRequest, UserDto>("users.update", request);
    return Results.Ok(result);
}));

app.MapDelete("/api/users/{id:int}", (int id) => Rpc(async () =>
{
    await clients.Users.CallAsync<DeleteUserRequest, object>(
        "users.delete", new DeleteUserRequest { Id = id });
    return Results.NoContent();
}));

// MOVIES

app.MapPost("/api/movies", (CreateMovieRequest request) => Rpc(async () =>
{
    var result = await clients.Movies.CallAsync<CreateMovieRequest, MovieDto>("movies.create", request);
    return Results.Created($"/api/movies/{result!.Id}", result);
}));

app.MapGet("/api/movies/{id:int}", (int id) => Rpc(async () =>
{
    var result = await clients.Movies.CallAsync<GetMovieRequest, MovieDto>(
        "movies.get", new GetMovieRequest { Id = id });
    return Results.Ok(result);
}));

app.MapGet("/api/movies", (int? page, int? pageSize) => Rpc(async () =>
{
    var request = new ListMoviesRequest { Page = page ?? 1, PageSize = pageSize ?? 50 };
    var result = await clients.Movies.CallAsync<ListMoviesRequest, List<MovieDto>>("movies.list", request);
    return Results.Ok(result);
}));

app.MapPut("/api/movies/{id:int}", (int id, UpdateMovieRequest request) => Rpc(async () =>
{
    request.Id = id;
    var result = await clients.Movies.CallAsync<UpdateMovieRequest, MovieDto>("movies.update", request);
    return Results.Ok(result);
}));

app.MapDelete("/api/movies/{id:int}", (int id) => Rpc(async () =>
{
    await clients.Movies.CallAsync<DeleteMovieRequest, object>(
        "movies.delete", new DeleteMovieRequest { Id = id });
    return Results.NoContent();
}));

// GENRES

app.MapPost("/api/genres", (CreateGenreRequest request) => Rpc(async () =>
{
    var result = await clients.Movies.CallAsync<CreateGenreRequest, GenreDto>("genres.create", request);
    return Results.Created($"/api/genres/{result!.Id}", result);
}));

app.MapGet("/api/genres", () => Rpc(async () =>
{
    var result = await clients.Movies.CallAsync<List<GenreDto>>("genres.list");
    return Results.Ok(result);
}));

app.MapDelete("/api/genres/{id:int}", (int id) => Rpc(async () =>
{
    await clients.Movies.CallAsync<DeleteGenreRequest, object>(
        "genres.delete", new DeleteGenreRequest { Id = id });
    return Results.NoContent();
}));

// MOVIE <-> GENRE LINKS

app.MapPost("/api/movies/{movieId:int}/genres/{genreId:int}", (int movieId, int genreId) => Rpc(async () =>
{
    var request = new AddMovieGenreRequest { MovieId = movieId, GenreId = genreId };
    await clients.Movies.CallAsync<AddMovieGenreRequest, object>("movies.addGenre", request);
    return Results.Ok();
}));

app.MapDelete("/api/movies/{movieId:int}/genres/{genreId:int}", (int movieId, int genreId) => Rpc(async () =>
{
    var request = new RemoveMovieGenreRequest { MovieId = movieId, GenreId = genreId };
    await clients.Movies.CallAsync<RemoveMovieGenreRequest, object>("movies.removeGenre", request);
    return Results.NoContent();
}));

// REVIEWS

app.MapPost("/api/reviews", (CreateReviewRequest request) => Rpc(async () =>
{
    var result = await clients.Reviews.CallAsync<CreateReviewRequest, ReviewDto>("reviews.create", request);
    return Results.Created($"/api/reviews/{result!.Id}", result);
}));

app.MapGet("/api/reviews/{id:int}", (int id) => Rpc(async () =>
{
    var result = await clients.Reviews.CallAsync<GetReviewRequest, ReviewDto>(
        "reviews.get", new GetReviewRequest { Id = id });
    return Results.Ok(result);
}));

app.MapGet("/api/reviews", (int? movieId, int? userId, int? page, int? pageSize) => Rpc(async () =>
{
    var request = new ListReviewsRequest
    {
        MovieId = movieId,
        UserId = userId,
        Page = page ?? 1,
        PageSize = pageSize ?? 50
    };
    var result = await clients.Reviews.CallAsync<ListReviewsRequest, List<ReviewDto>>("reviews.list", request);
    return Results.Ok(result);
}));

app.MapPut("/api/reviews/{id:int}", (int id, UpdateReviewRequest request) => Rpc(async () =>
{
    request.Id = id;
    var result = await clients.Reviews.CallAsync<UpdateReviewRequest, ReviewDto>("reviews.update", request);
    return Results.Ok(result);
}));

app.MapDelete("/api/reviews/{id:int}", (int id) => Rpc(async () =>
{
    await clients.Reviews.CallAsync<DeleteReviewRequest, object>(
        "reviews.delete", new DeleteReviewRequest { Id = id });
    return Results.NoContent();
}));

// ANALYTICS

app.MapGet("/api/analytics/movies/{movieId:int}/rating", (int movieId) => Rpc(async () =>
{
    var result = await clients.Reviews.CallAsync<GetMovieRatingRequest, MovieRatingDto>(
        "analytics.movieRating", new GetMovieRatingRequest { MovieId = movieId });
    return Results.Ok(result);
}));

app.MapGet("/api/analytics/top-movies", (int? limit) => Rpc(async () =>
{
    var request = new TopMoviesRequest { Limit = limit ?? 10 };
    var topMovies = await clients.Reviews.CallAsync<TopMoviesRequest, List<TopMovieDto>>(
        "analytics.topMovies", request);

    var enriched = new List<object>();
    foreach (var movie in topMovies ?? new List<TopMovieDto>())
    {
        MovieDto? movieInfo = null;
        try
        {
            movieInfo = await clients.Movies.CallAsync<GetMovieRequest, MovieDto>(
                "movies.get", new GetMovieRequest { Id = movie.MovieId });
        }
        catch (RpcException)
        {
            // фильм мог быть удалЄн Ч Unknown
        }

        enriched.Add(new
        {
            movie.MovieId,
            Title = movieInfo?.Title ?? "Unknown",
            Director = movieInfo?.DirectorName ?? "Unknown",
            movie.AverageScore,
            movie.ReviewsCount
        });
    }

    return Results.Ok(enriched);
}));

app.MapGet("/api/analytics/top-reviewers", (int? limit) => Rpc(async () =>
{
    var request = new TopReviewersRequest { Limit = limit ?? 10 };
    var topReviewers = await clients.Reviews.CallAsync<TopReviewersRequest, List<TopReviewerDto>>(
        "analytics.topReviewers", request);

    var enriched = new List<object>();
    foreach (var reviewer in topReviewers ?? new List<TopReviewerDto>())
    {
        UserDto? userInfo = null;
        try
        {
            userInfo = await clients.Users.CallAsync<GetUserRequest, UserDto>(
                "users.get", new GetUserRequest { Id = reviewer.UserId });
        }
        catch (RpcException)
        {
            // пользователь мог быть удалЄн
        }

        enriched.Add(new
        {
            reviewer.UserId,
            Username = userInfo?.Username ?? "Unknown",
            reviewer.ReviewsCount
        });
    }

    return Results.Ok(enriched);
}));

app.MapGet("/api/analytics/monthly-activity", (int? limit) => Rpc(async () =>
{
    var request = new MonthlyActivityRequest { Limit = limit ?? 12 };
    var result = await clients.Reviews.CallAsync<MonthlyActivityRequest, List<MonthlyActivityDto>>(
        "analytics.monthlyActivity", request);
    return Results.Ok(result);
}));

app.MapGet("/api/analytics/rating-distribution", () => Rpc(async () =>
{
    var result = await clients.Reviews.CallAsync<List<RatingDistributionDto>>(
        "analytics.ratingDistribution");
    return Results.Ok(result);
}));

// HEALTH CHECK

app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.Run();