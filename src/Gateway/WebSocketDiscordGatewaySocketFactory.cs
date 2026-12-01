using System.Net.WebSockets;

namespace Sufficit.Gateway.Discord.Gateway;

public sealed class WebSocketDiscordGatewaySocketFactory : IDiscordGatewaySocketFactory
{
    public async Task<IDiscordGatewaySocket> ConnectAsync(Uri address, CancellationToken ct)
    {
        var socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(address, ct).ConfigureAwait(false);
            return new WebSocketDiscordGatewaySocket(socket);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
