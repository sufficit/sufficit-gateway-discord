namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>The gateway's transport, so the protocol can be tested without a network.</summary>
public interface IDiscordGatewaySocket : IAsyncDisposable
{
    Task SendAsync(string json, CancellationToken ct);

    /// <summary>Next complete text payload, or the close frame.</summary>
    Task<DiscordGatewayFrame> ReceiveAsync(CancellationToken ct);

    /// <summary>Closes without ending the session, so it can be resumed.</summary>
    Task CloseAsync(CancellationToken ct);
}
