namespace Sufficit.Gateway.Discord.Gateway;

public interface IDiscordGatewaySocketFactory
{
    Task<IDiscordGatewaySocket> ConnectAsync(Uri address, CancellationToken ct);
}
