namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>
/// Discord closed the connection for a reason that reconnecting cannot fix: a wrong token, or an
/// intent the application is not allowed to use. Somebody has to change the configuration.
/// </summary>
public sealed class DiscordGatewayFatalException(int closeCode, string message) : Exception(message)
{
    public int CloseCode { get; } = closeCode;
}
