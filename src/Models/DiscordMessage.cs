namespace Sufficit.Gateway.Discord.Models;

/// <param name="GuildId">Sent by the gateway only; a REST read leaves it empty.</param>
/// <param name="ReferencedMessage">The message this one answers, when Discord includes it.</param>
public sealed record DiscordMessage(string Id, string ChannelId, DiscordUser? Author = null,
    string? Content = null, DateTimeOffset? Timestamp = null, string? GuildId = null,
    IReadOnlyList<DiscordUser>? Mentions = null, bool MentionEveryone = false,
    DiscordMessageReference? MessageReference = null, DiscordMessage? ReferencedMessage = null);
