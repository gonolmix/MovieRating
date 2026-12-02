using Microsoft.EntityFrameworkCore;
using MovieRating.Common.Rpc.Contracts.UserContracts;
using MovieRating.Common.Rpc;
using MovieRating.Common.Rpc.Models;
using MovieRating.Data;
using MovieRating.Data.Entities;
using System.Net;

namespace MovieRating.UserService;

public sealed class UserRpcService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<UserRpcService> _logger;
    private readonly TcpRpcServer _server;

    public UserRpcService(
        IServiceProvider services,
        ILogger<UserRpcService> logger,
        IConfiguration configuration)
    {
        _services = services;
        _logger = logger;

        var port = configuration.GetValue<int>("ServicePort");
        if (port == 0)
        {
            port = 7001;
        }

        _server = new TcpRpcServer(new IPEndPoint(IPAddress.Any, port));

        RegisterHandlers();
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("UserService TCP RPC starting...");
        return _server.StartAsync(stoppingToken);
    }

    private void RegisterHandlers()
    {
        _server.Register<CreateUserRequest>("users.create", async (request, ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username))
            {
                throw new RpcException("VALIDATION", "Username is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                throw new RpcException("VALIDATION", "Email is required.");
            }

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var email = request.Email.Trim();

            if (await db.Users.AnyAsync(u => u.Email == email, ct))
            {
                throw new RpcException("CONFLICT", "User with this email already exists.");
            }

            var user = new User
            {
                Username = request.Username.Trim(),
                Email = email,
                CreatedAt = DateTime.UtcNow
            };

            db.Users.Add(user);
            await db.SaveChangesAsync(ct);

            return Map(user);
        });

        _server.Register<GetUserRequest>("users.get", async (request, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == request.Id, ct);

            if (user is null)
            {
                throw new RpcException("NOT_FOUND", "User not found.");
            }

            return Map(user);
        });

        _server.Register<ListUsersRequest>("users.list", async (request, ct) =>
        {
            var page = request.Page <= 0 ? 1 : request.Page;
            var pageSize = request.PageSize <= 0 ? 50 : Math.Min(request.PageSize, 200);

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var users = await db.Users
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return users.Select(Map).ToList();
        });

        _server.Register<UpdateUserRequest>("users.update", async (request, ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Username))
            {
                throw new RpcException("VALIDATION", "Username is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                throw new RpcException("VALIDATION", "Email is required.");
            }

            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.Id, ct);

            if (user is null)
            {
                throw new RpcException("NOT_FOUND", "User not found.");
            }

            var email = request.Email.Trim();

            if (user.Email != email && await db.Users.AnyAsync(u => u.Email == email, ct))
            {
                throw new RpcException("CONFLICT", "User with this email already exists.");
            }

            user.Username = request.Username.Trim();
            user.Email = email;

            await db.SaveChangesAsync(ct);

            return Map(user);
        });

        _server.Register<DeleteUserRequest>("users.delete", async (request, ct) =>
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = await db.Users.FirstOrDefaultAsync(u => u.Id == request.Id, ct);

            if (user is null)
            {
                throw new RpcException("NOT_FOUND", "User not found.");
            }

            db.Users.Remove(user);
            await db.SaveChangesAsync(ct);

            return new { success = true };
        });
    }

    private static UserDto Map(User user)
    {
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }
}