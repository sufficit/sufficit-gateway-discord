namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>One thing read from the gateway socket: a text payload, or the close with its code.</summary>
public sealed record DiscordGatewayFrame(string? Text, int? CloseCode = null)
{
    public bool Closed => Text is null;
}
