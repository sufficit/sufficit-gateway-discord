using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// The one access rule: a person reaches a server only when they run it and the bot is in it, and
/// a channel only when it belongs to such a server. A refusal never says whether the server or
/// channel exists.
/// </summary>
public sealed class ServerAccess(IDiscordRestClient rest, BotServerDirectory bot)
{
    private const string Refusal = "That server or channel is not connected to your account.";

    public async Task EnsureServerAsync(DiscordCaller caller, string serverId, CancellationToken ct)
    {
        if (!caller.ManagedServers.ContainsKey(serverId) || !await bot.ContainsAsync(serverId, ct).ConfigureAwait(false))
            throw new DiscordToolException(Refusal);
    }

    public async Task<DiscordChannel> EnsureChannelAsync(DiscordCaller caller, string channelId, CancellationToken ct)
    {
        var channel = await rest.GetChannelAsync(channelId, ct).ConfigureAwait(false);
        if (channel?.GuildId is null || !channel.HasMessages) throw new DiscordToolException(Refusal);
        await EnsureServerAsync(caller, channel.GuildId, ct).ConfigureAwait(false);
        return channel;
    }
}
