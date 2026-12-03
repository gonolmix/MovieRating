using System.Net;
using System.Net.Sockets;
using MovieRating.Common.Rpc;

namespace MovieRating.Resolver;

public sealed class ServiceClients
{
    public TcpRpcClient Users { get; }
    public TcpRpcClient Movies { get; }
    public TcpRpcClient Reviews { get; }

    public ServiceClients(IConfiguration configuration)
    {
        Users = CreateClient(configuration, "UserService");
        Movies = CreateClient(configuration, "MovieService");
        Reviews = CreateClient(configuration, "ReviewService");
    }

    private static TcpRpcClient CreateClient(IConfiguration config, string serviceName)
    {
        var host = config[$"Services:{serviceName}:Host"] ?? "localhost";
        var port = config.GetValue<int>($"Services:{serviceName}:Port");

        if (port == 0)
            throw new InvalidOperationException($"Port for service '{serviceName}' is not configured.");

        var addresses = Dns.GetHostAddresses(host);
        var address = addresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)
                      ?? addresses.FirstOrDefault()
                      ?? throw new InvalidOperationException($"Cannot resolve host '{host}'.");

        return new TcpRpcClient(new IPEndPoint(address, port));
    }
}