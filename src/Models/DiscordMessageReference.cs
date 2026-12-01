namespace Sufficit.Gateway.Discord.Models;

public sealed record DiscordMessageReference(string? MessageId = null, string? ChannelId = null,
    string? GuildId = null);
