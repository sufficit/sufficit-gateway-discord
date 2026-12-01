using System.Net;

namespace Sufficit.Gateway.Discord.Rest;

/// <summary>A REST call Discord refused. The message never carries the token or the request body.</summary>
public sealed class DiscordApiException(HttpStatusCode statusCode, int? discordCode, string message)
    : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>Discord's own JSON error code (for example 50001 "Missing Access"), when sent.</summary>
    public int? DiscordCode { get; } = discordCode;

    /// <summary>The bot is not in that server/channel, or lacks the permission to see it.</summary>
    public bool IsAccessDenied => StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound;
}
