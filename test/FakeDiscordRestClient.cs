using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>What the bot can see in the fake Discord, and a record of what it was asked to do.</summary>
internal sealed class FakeDiscordRestClient : IDiscordRestClient
{
    public List<DiscordGuild> BotServers { get; } = [];
    public Dictionary<string, DiscordChannel> Channels { get; } = [];
    public Dictionary<string, List<DiscordMessage>> Messages { get; } = [];
    public List<(string ChannelId, string Text, string? ReplyTo)> Sent { get; } = [];
    public List<string> HistoryReads { get; } = [];

    public Task<DiscordUser> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(new DiscordUser("999", "bot", Bot: true));

    public Task<DiscordGatewayInfo> GetGatewayAsync(CancellationToken ct = default) => Task.FromResult(new DiscordGatewayInfo("wss://fake"));

    public Task<IReadOnlyList<DiscordGuild>> GetGuildsAsync(string? after = null, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DiscordGuild>>(BotServers);

    public Task<DiscordGuild?> GetGuildAsync(string guildId, CancellationToken ct = default) =>
        Task.FromResult(BotServers.FirstOrDefault(server => server.Id == guildId));

    public Task<DiscordGuildMember?> GetGuildMemberAsync(string guildId, string userId, CancellationToken ct = default) =>
        Task.FromResult<DiscordGuildMember?>(null);

    public Task<IReadOnlyList<DiscordChannel>> GetGuildChannelsAsync(string guildId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DiscordChannel>>([.. Channels.Values.Where(channel => channel.GuildId == guildId && !channel.IsThread)]);

    public Task<IReadOnlyList<DiscordChannel>> GetActiveThreadsAsync(string guildId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DiscordChannel>>([.. Channels.Values.Where(channel => channel.GuildId == guildId && channel.IsThread)]);

    public Task<DiscordChannel?> GetChannelAsync(string channelId, CancellationToken ct = default) =>
        Task.FromResult(Channels.GetValueOrDefault(channelId));

    public Task<IReadOnlyList<DiscordMessage>> GetMessagesAsync(string channelId, DiscordMessageQuery? query = null, CancellationToken ct = default)
    {
        HistoryReads.Add(channelId);
        return Task.FromResult<IReadOnlyList<DiscordMessage>>(Messages.GetValueOrDefault(channelId) ?? []);
    }

    public Task<DiscordMessage> SendMessageAsync(string channelId, string content, string? replyToMessageId = null, CancellationToken ct = default)
    {
        Sent.Add((channelId, content, replyToMessageId));
        return Task.FromResult(new DiscordMessage("7000", channelId));
    }

    public Task<DiscordChannel> OpenDirectChannelAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult(new DiscordChannel("8000", DiscordChannelType.DirectMessage));
}
