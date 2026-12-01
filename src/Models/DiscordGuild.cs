namespace Sufficit.Gateway.Discord.Models;

/// <param name="Roles">Present on a full guild read; absent on the bot's guild list.</param>
public sealed record DiscordGuild(string Id, string? Name = null, string? OwnerId = null,
    IReadOnlyList<DiscordRole>? Roles = null);
