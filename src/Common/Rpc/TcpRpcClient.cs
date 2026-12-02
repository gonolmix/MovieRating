using MovieRating.Common.Rpc.Models;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace MovieRating.Common.Rpc;

public class TcpRpcClient
{
    private readonly IPEndPoint _endpoint;
    private readonly JsonSerializerOptions _options;

    public TcpRpcClient(IPEndPoint endpoint, JsonSerializerOptions? options = null)
    {
        _endpoint = endpoint;
        _options = options ?? RpcJson.Options;
    }

    public Task<TResult?> CallAsync<TResult>(
        string method,
        CancellationToken ct = default)
    {
        return CallAsync<EmptyRequest, TResult>(method, new EmptyRequest(), ct);
    }

    public async Task<TResult?> CallAsync<TRequest, TResult>(
        string method,
        TRequest payload,
        CancellationToken ct = default)
    {
        using var tcpClient = new TcpClient();
        await tcpClient.ConnectAsync(_endpoint.Address, _endpoint.Port, ct);

        await using var stream = tcpClient.GetStream();

        var request = new RpcRequest
        {
            Method = method,
            Params = JsonSerializer.SerializeToElement(payload, _options)
        };

        await RpcFrameCodec.WriteAsync(stream, request, _options, ct);

        var response = await RpcFrameCodec.ReadAsync<RpcResponse>(stream, _options, ct);

        if (response is null)
        {
            throw new IOException("Connection was closed before receiving response.");
        }

        if (!response.Success)
        {
            throw new RpcException(
                response.Error?.Code ?? "ERROR",
                response.Error?.Message ?? "Unknown error.");
        }

        if (response.Result is null)
        {
            return default;
        }

        return response.Result.Value.Deserialize<TResult>(_options);
    }
}