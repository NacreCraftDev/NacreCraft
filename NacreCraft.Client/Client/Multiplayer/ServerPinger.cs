using System.Buffers.Binary;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using NacreCraft.Config;
using NacreCraft.Network.Protocol.Status;

namespace NacreCraft.Client.Multiplayer;

//ServerPingResult one status ping result, maps to the data MultiplayerScreen shows per server row
public sealed record ServerPingResult(int Latency, ServerStatus? Status, string? Error)
{
    public bool Success => Status is not null;
}

//ServerPinger performs a vanilla status handshake directly over TCP
//It sends Handshake(next=status) -> StatusRequest -> Ping and reads StatusResponse + Pong, then reports round-trip time
public static class ServerPinger
{
    private const int DefaultTimeoutMs = 3000;

    public static async Task<ServerPingResult> PingAsync(string host, int port, int timeoutMs = DefaultTimeoutMs)
    {
        try
        {
            using var timeout = new CancellationTokenSource(timeoutMs);
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(host, port, timeout.Token);
            await using var stream = tcp.GetStream();

            await WritePacketAsync(stream, BuildHandshake(host, port), timeout.Token);
            await WritePacketAsync(stream, BuildStatusRequest(), timeout.Token);
            var (statusId, statusPayload) = await ReadPacketAsync(stream, timeout.Token);
            if (statusId != 0)
                return new ServerPingResult(-1, null, $"Unexpected status packet id {statusId}");

            var json = ReadString(statusPayload, 0, out _);
            var status = ParseStatus(json);
            if (status is null)
                return new ServerPingResult(-1, null, "Status response was not valid JSON");

            var started = Stopwatch.GetTimestamp();
            var pingPayload = new byte[8];
            BinaryPrimitives.WriteInt64BigEndian(pingPayload, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            await WritePacketAsync(stream, BuildPacket(1, pingPayload), timeout.Token);
            var (pongId, _) = await ReadPacketAsync(stream, timeout.Token);
            if (pongId != 1)
                return new ServerPingResult(-1, status, $"Unexpected pong packet id {pongId}");

            var latency = (int)Math.Round(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return new ServerPingResult(latency, status, null);
        }
        catch (Exception ex)
        {
            return new ServerPingResult(-1, null, ex.Message);
        }
    }

    //ParseStatus accepts both NC's string description and vanilla's chat-component object
    private static ServerStatus? ParseStatus(string json)
    {
        var status = ServerStatus.FromJson(json);
        if (status is not null) return status;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var description = root.TryGetProperty("description", out var descriptionNode)
                ? ReadDescription(descriptionNode)
                : string.Empty;
            ServerStatus.PlayersData? players = null;
            if (root.TryGetProperty("players", out var playersNode))
            {
                players = new ServerStatus.PlayersData
                {
                    Max = playersNode.TryGetProperty("max", out var max) ? max.GetInt32() : 0,
                    Online = playersNode.TryGetProperty("online", out var online) ? online.GetInt32() : 0
                };
            }
            ServerStatus.VersionData? version = null;
            if (root.TryGetProperty("version", out var versionNode))
            {
                version = new ServerStatus.VersionData
                {
                    Name = versionNode.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
                    Protocol = versionNode.TryGetProperty("protocol", out var protocol) ? protocol.GetInt32() : 0
                };
            }
            ServerStatus.FaviconData? favicon = null;
            if (root.TryGetProperty("favicon", out var faviconNode) && faviconNode.GetString() is { } base64)
                favicon = ServerStatus.FaviconData.FromBase64(base64);
            return new ServerStatus
            {
                Description = description,
                Players = players,
                Version = version,
                Favicon = favicon,
                EnforcesSecureChat = root.TryGetProperty("enforcesSecureChat", out var secure) && secure.GetBoolean()
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    //ReadDescription flattens {"text":"...","extra":[...]} into plain text
    private static string ReadDescription(JsonElement node)
    {
        if (node.ValueKind == JsonValueKind.String) return node.GetString() ?? string.Empty;
        if (node.ValueKind != JsonValueKind.Object) return string.Empty;
        var builder = new StringBuilder();
        if (node.TryGetProperty("text", out var text)) builder.Append(text.GetString());
        if (node.TryGetProperty("extra", out var extra) && extra.ValueKind == JsonValueKind.Array)
            foreach (var child in extra.EnumerateArray()) builder.Append(ReadDescription(child));
        return builder.ToString();
    }

    private static byte[] BuildHandshake(string host, int port)
    {
        using var payload = new MemoryStream();
        WriteVarInt(payload, SharedConstants.ProtocolVersion);
        WriteString(payload, host);
        Span<byte> portBytes = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(portBytes, (ushort)port);
        payload.Write(portBytes);
        WriteVarInt(payload, 1); // next state: status
        return BuildPacket(0, payload.ToArray());
    }

    private static byte[] BuildStatusRequest() => BuildPacket(0, Array.Empty<byte>());

    private static byte[] BuildPacket(int id, byte[] payload)
    {
        using var packet = new MemoryStream();
        WriteVarInt(packet, id);
        packet.Write(payload);
        var body = packet.ToArray();
        using var framed = new MemoryStream();
        WriteVarInt(framed, body.Length);
        framed.Write(body);
        return framed.ToArray();
    }

    private static async Task WritePacketAsync(NetworkStream stream, byte[] packet, CancellationToken token)
        => await stream.WriteAsync(packet, token);

    private static async Task<(int Id, byte[] Payload)> ReadPacketAsync(NetworkStream stream, CancellationToken token)
    {
        var length = await ReadVarIntAsync(stream, token);
        if (length < 0 || length > 8 * 1024 * 1024) throw new InvalidDataException("Invalid packet length");
        var buffer = new byte[length];
        await stream.ReadExactlyAsync(buffer, token);
        var offset = 0;
        var id = ReadVarInt(buffer, ref offset);
        return (id, buffer[offset..]);
    }

    private static async Task<int> ReadVarIntAsync(NetworkStream stream, CancellationToken token)
    {
        var value = 0;
        for (var i = 0; i < 5; i++)
        {
            var buffer = new byte[1];
            await stream.ReadExactlyAsync(buffer, token);
            value |= (buffer[0] & 0x7F) << (i * 7);
            if ((buffer[0] & 0x80) == 0) return value;
        }
        throw new InvalidDataException("VarInt is too long");
    }

    private static void WriteVarInt(Stream stream, int value)
    {
        var unsigned = (uint)value;
        while (unsigned >= 0x80)
        {
            stream.WriteByte((byte)(unsigned | 0x80));
            unsigned >>= 7;
        }
        stream.WriteByte((byte)unsigned);
    }

    private static int ReadVarInt(byte[] data, ref int offset)
    {
        var value = 0;
        for (var i = 0; i < 5; i++)
        {
            var b = data[offset++];
            value |= (b & 0x7F) << (i * 7);
            if ((b & 0x80) == 0) return value;
        }
        throw new InvalidDataException("VarInt is too long");
    }

    private static void WriteString(Stream stream, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        WriteVarInt(stream, bytes.Length);
        stream.Write(bytes);
    }

    private static string ReadString(byte[] data, int offset, out int end)
    {
        var length = ReadVarInt(data, ref offset);
        end = offset + length;
        return Encoding.UTF8.GetString(data, offset, length);
    }
}
