using System.Buffers.Binary;
using System.Text.Json;

namespace MovieRating.Common.Rpc;

public static class RpcFrameCodec
{
    public const int MaxMessageSize = 8 * 1024 * 1024; // 8 MB

    public static async Task WriteAsync<T>(
        Stream stream,
        T message,
        JsonSerializerOptions options,
        CancellationToken ct = default)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(message, options);

        if (bytes.Length > MaxMessageSize)
        {
            throw new InvalidOperationException("Message is too large.");
        }

        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);

        await stream.WriteAsync(header, ct);
        await stream.WriteAsync(bytes, ct);
        await stream.FlushAsync(ct);
    }

    public static async Task<T?> ReadAsync<T>(
        Stream stream,
        JsonSerializerOptions options,
        CancellationToken ct = default)
    {
        var header = await ReadExactAsync(stream, 4, ct);
        if (header is null)
        {
            return default;
        }

        var length = BinaryPrimitives.ReadInt32LittleEndian(header);

        if (length < 0 || length > MaxMessageSize)
        {
            throw new InvalidDataException("Invalid frame length.");
        }

        var body = await ReadExactAsync(stream, length, ct);
        if (body is null)
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(body, options);
    }

    private static async Task<byte[]?> ReadExactAsync(
        Stream stream,
        int count,
        CancellationToken ct)
    {
        var buffer = new byte[count];
        var read = 0;

        while (read < count)
        {
            var n = await stream.ReadAsync(buffer.AsMemory(read, count - read), ct);

            if (n == 0)
            {
                return null;
            }

            read += n;
        }

        return buffer;
    }
}