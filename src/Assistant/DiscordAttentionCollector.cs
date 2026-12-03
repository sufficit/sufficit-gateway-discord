using Microsoft.Extensions.Logging;
using Sufficit.Gateway.Discord.Attention;
using Sufficit.Gateway.Discord.Gateway;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Gateway handler that records who is waiting for whom: a new server message that mentions or
/// answers a watched person, in a server that person runs, becomes a pending item. Private events
/// are routed by the private message handler.
/// </summary>
public sealed class DiscordAttentionCollector(IDiscordWatchStore watch, IDiscordAttentionStore inbox,
    DiscordAssistantOptions options, TimeProvider clock, ILogger<DiscordAttentionCollector> logger,
    Func<DiscordGatewayDispatch, CancellationToken, Task>? privateHandler = null)
    : IDiscordGatewayEventHandler
{
    public async Task OnDispatchAsync(DiscordGatewayDispatch dispatch, CancellationToken ct)
    {
        if (dispatch.Type != DiscordGatewayDispatch.MessageCreate || !dispatch.Data.TryGetProperty("guild_id", out _))
        {
            if (privateHandler is not null) await privateHandler(dispatch, ct);
            return;
        }
        if (dispatch.Read<DiscordMessage>() is not { GuildId: not null, Author.Bot: false } message) return;
        // Most messages mention and answer nobody: those never reach the watch list.
        if (message.Mentions is not { Count: > 0 } && message.ReferencedMessage is null) return;

        var watched = await watch.WatchedInAsync(message.GuildId, ct).ConfigureAwait(false);
        if (watched.Count == 0) return;
        foreach (var attention in DiscordAttentionClassifier.Classify(message, watched))
        {
            var text = message.Content ?? string.Empty;
            await inbox.AddAsync(attention.UserId, new DiscordPendingItem(message.Id,
                attention.Kind == DiscordAttentionKind.Reply ? "reply" : "mention",
                message.GuildId, message.ChannelId, message.Author!.Id, message.Author.DisplayName,
                text.Length > options.ExcerptLength ? text[..options.ExcerptLength] : text,
                message.Timestamp ?? clock.GetUtcNow()), ct).ConfigureAwait(false);
            logger.LogInformation("Pending {Kind} recorded in server {Server}.", attention.Kind, message.GuildId);
        }
    }
}
