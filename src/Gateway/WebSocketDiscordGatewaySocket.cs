using System.Net.WebSockets;
using System.Text;

namespace Sufficit.Gateway.Discord.Gateway;

/// <summary><see cref="IDiscordGatewaySocket"/> over a connected <see cref="WebSocket"/>.</summary>
public sealed class WebSocketDiscordGatewaySocket(WebSocket socket) : IDiscordGatewaySocket
{
    /// <summary>Upper bound of one payload; a larger one is treated as a broken connection.</summary>
    private const int MaxPayloadBytes = 8 * 1024 * 1024;

    public Task SendAsync(string json, CancellationToken ct) =>
        socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, ct);

    public async Task<DiscordGatewayFrame> ReceiveAsync(CancellationToken ct)
    {
        var buffer = new byte[16 * 1024];
        using var payload = new MemoryStream();
        while (true)
        {
            WebSocketReceiveResult result;
            try
            {
                result = await socket.ReceiveAsync(buffer, ct).ConfigureAwait(false);
            }
            catch (WebSocketException)
            {
                return new DiscordGatewayFrame(null); // dropped without a close frame
            }
            if (result.MessageType == WebSocketMessageType.Close)
                return new DiscordGatewayFrame(null, (int?)result.CloseStatus);
            payload.Write(buffer, 0, result.Count);
            if (payload.Length > MaxPayloadBytes) return new DiscordGatewayFrame(null);
            if (result.EndOfMessage) return new DiscordGatewayFrame(Encoding.UTF8.GetString(payload.GetBuffer(), 0, (int)payload.Length));
        }
    }

    public async Task CloseAsync(CancellationToken ct)
    {
        if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived)) return;
        try
        {
            // 1000/1001 would end the session on Discord's side; any other code keeps it resumable.
            await socket.CloseOutputAsync((WebSocketCloseStatus)4000, "reconnect", ct).ConfigureAwait(false);
        }
        catch (WebSocketException) { }
    }

    public ValueTask DisposeAsync()
    {
        socket.Dispose();
        return ValueTask.CompletedTask;
    }
}
