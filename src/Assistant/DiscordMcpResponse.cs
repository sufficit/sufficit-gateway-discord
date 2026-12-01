namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>What the host writes back: an HTTP status, an optional JSON body and extra headers.</summary>
public sealed record DiscordMcpResponse(int StatusCode, string? Body, IReadOnlyDictionary<string, string> Headers);
