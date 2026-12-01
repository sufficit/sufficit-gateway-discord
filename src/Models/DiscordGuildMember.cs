namespace Sufficit.Gateway.Discord.Models;

public sealed record DiscordGuildMember(DiscordUser? User = null, string? Nick = null,
    IReadOnlyList<string>? Roles = null);
