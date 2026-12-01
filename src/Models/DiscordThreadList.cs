namespace Sufficit.Gateway.Discord.Models;

/// <summary>Answer of <c>GET /guilds/{id}/threads/active</c>.</summary>
public sealed record DiscordThreadList(IReadOnlyList<DiscordChannel>? Threads = null);
