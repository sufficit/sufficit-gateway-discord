using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Rest;

/// <summary>The REST calls a bot needs to read and write in the servers it was added to.</summary>
public interface IDiscordRestClient
{
    Task<DiscordUser> GetCurrentUserAsync(CancellationToken ct = default);

    Task<DiscordGatewayInfo> GetGatewayAsync(CancellationToken ct = default);

    /// <summary>Servers the bot is in (up to 200 per page; <paramref name="after"/> continues).</summary>
    Task<IReadOnlyList<DiscordGuild>> GetGuildsAsync(string? after = null, CancellationToken ct = default);

    /// <summary>One server with its roles; null when the bot is not in it.</summary>
    Task<DiscordGuild?> GetGuildAsync(string guildId, CancellationToken ct = default);

    /// <summary>A person's membership of a server; null when they are not a member.</summary>
    Task<DiscordGuildMember?> GetGuildMemberAsync(string guildId, string userId, CancellationToken ct = default);

    Task<IReadOnlyList<DiscordChannel>> GetGuildChannelsAsync(string guildId, CancellationToken ct = default);

    Task<IReadOnlyList<DiscordChannel>> GetActiveThreadsAsync(string guildId, CancellationToken ct = default);

    /// <summary>One channel; null when the bot cannot see it.</summary>
    Task<DiscordChannel?> GetChannelAsync(string channelId, CancellationToken ct = default);

    /// <summary>Messages of a channel, newest first, as Discord returns them.</summary>
    Task<IReadOnlyList<DiscordMessage>> GetMessagesAsync(string channelId, DiscordMessageQuery? query = null,
        CancellationToken ct = default);

    /// <summary>Sends text to a channel, optionally as an answer to one of its messages.</summary>
    Task<DiscordMessage> SendMessageAsync(string channelId, string content, string? replyToMessageId = null,
        CancellationToken ct = default);

    /// <summary>Opens (or returns) the bot's direct conversation with a person.</summary>
    Task<DiscordChannel> OpenDirectChannelAsync(string userId, CancellationToken ct = default);
}
