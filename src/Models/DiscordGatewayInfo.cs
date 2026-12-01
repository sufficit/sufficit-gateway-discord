namespace Sufficit.Gateway.Discord.Models;

/// <summary>Answer of <c>GET /gateway/bot</c>.</summary>
public sealed record DiscordGatewayInfo(string Url, int Shards = 1);
