namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>
/// Receives every event of the connection, in order. A slow handler delays the next event and the
/// reading of heartbeats' acknowledgements, so hand long work to a queue. An exception is logged
/// and does not drop the connection.
/// </summary>
public interface IDiscordGatewayEventHandler
{
    Task OnDispatchAsync(DiscordGatewayDispatch dispatch, CancellationToken ct);
}
