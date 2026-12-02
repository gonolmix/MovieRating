using MovieRating.Common.Rpc.Models;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace MovieRating.Common.Rpc;

public class TcpRpcServer
{
    private readonly TcpListener _listener;
    private readonly JsonSerializerOptions _options;

    private readonly ConcurrentDictionary<string, Func<JsonElement, CancellationToken, Task<object?>>> _handlers = new();

    public TcpRpcServer(IPEndPoint endpoint, JsonSerializerOptions? options = null)
    {
        _listener = new TcpListener(endpoint);
        _options = options ?? RpcJson.Options;
    }

    public void Register<TRequest>(
        string method,
        Func<TRequest, CancellationToken, Task<object?>> handler)
    {
        _handlers[method] = async (parameters, ct) =>
        {
            TRequest request;

            if (parameters.ValueKind == JsonValueKind.Undefined || parameters.ValueKind == JsonValueKind.Null)
            {
                request = JsonSerializer.Deserialize<TRequest>("{}", _options)!;
            }
            else
            {
                request = parameters.Deserialize<TRequest>(_options)!;
            }

            return await handler(request, ct);
        };
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        _listener.Start();

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(ct);
                _ = HandleClientAsync(client, ct);
            }
        }
        finally
        {
            _listener.Stop();
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using var _ = client;
        await using var stream = client.GetStream();

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var request = await RpcFrameCodec.ReadAsync<RpcRequest>(stream, _options, ct);
                if (request is null)
                {
                    break;
                }

                var response = await DispatchAsync(request, ct);
                await RpcFrameCodec.WriteAsync(stream, response, _options, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // нормальная остановка
        }
        catch (IOException)
        {
            // клиент оборвал соединение
        }
        catch (InvalidDataException)
        {
            // пришёл битый кадр
        }
    }

    private async Task<RpcResponse> DispatchAsync(RpcRequest request, CancellationToken ct)
    {
        try
        {
            if (!_handlers.TryGetValue(request.Method, out var handler))
            {
                return new RpcResponse
                {
                    Id = request.Id,
                    Success = false,
                    Error = new RpcError
                    {
                        Code = "METHOD_NOT_FOUND",
                        Message = $"Method '{request.Method}' not found."
                    }
                };
            }

            var result = await handler(request.Params ?? default, ct);

            JsonElement? resultElement = result is null
                ? null
                : JsonSerializer.SerializeToElement(result, result.GetType(), _options);

            return new RpcResponse
            {
                Id = request.Id,
                Success = true,
                Result = resultElement
            };
        }
        catch (RpcException ex)
        {
            return new RpcResponse
            {
                Id = request.Id,
                Success = false,
                Error = new RpcError
                {
                    Code = ex.Code,
                    Message = ex.Message
                }
            };
        }
        catch (Exception ex)
        {
            return new RpcResponse
            {
                Id = request.Id,
                Success = false,
                Error = new RpcError
                {
                    Code = "INTERNAL",
                    Message = ex.Message
                }
            };
        }
    }
}