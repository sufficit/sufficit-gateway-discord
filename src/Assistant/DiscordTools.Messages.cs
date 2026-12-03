using System.Text.Json;
using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

public sealed partial class DiscordTools
{
    private async Task<object> ReadAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        var channelId = DiscordToolArguments.RequiredId(arguments, "channelId");
        var channel = await access.EnsureChannelAsync(caller, channelId, ct).ConfigureAwait(false);
        var messages = await rest.GetMessagesAsync(channelId, new DiscordMessageQuery(
            DiscordToolArguments.Int(arguments, "limit", 30, 1, 100), DiscordToolArguments.OptionalId(arguments, "before")), ct)
            .ConfigureAwait(false);
        return new
        {
            channel = new { id = channel.Id, name = channel.Name, serverId = channel.GuildId },
            // Discord answers newest first; a conversation reads better in the order it happened.
            messages = messages.Reverse().Select(View),
        };
    }

    private async Task<object> PendingAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        // An item of a server the person no longer runs is not shown: access is decided now, not
        // when the message arrived.
        var items = (await inbox.PendingAsync(caller.UserId, ct).ConfigureAwait(false))
            .Where(item => item.ServerId == "0" || caller.ManagedServers.ContainsKey(item.ServerId));
        return new
        {
            pending = items.Select(item => new
            {
                id = item.Id,
                kind = item.Kind,
                from = new { id = item.AuthorId, name = item.AuthorName },
                server = item.ServerId == "0" ? null : new { id = item.ServerId, name = caller.ManagedServers[item.ServerId] },
                channelId = item.ChannelId,
                excerpt = item.Excerpt,
                at = item.At,
            }),
        };
    }

    private async Task<object> AcknowledgeAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        var all = arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty("all", out var flag)
            && flag.ValueKind == JsonValueKind.True;
        var ids = DiscordToolArguments.Ids(arguments, "ids");
        if (!all && ids is null or { Count: 0 }) throw new DiscordToolException("Pass 'ids' or all=true.");
        return new { acknowledged = await inbox.AcknowledgeAsync(caller.UserId, all ? null : ids, ct).ConfigureAwait(false) };
    }

    private async Task<object> SendAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        var channelId = DiscordToolArguments.RequiredId(arguments, "channelId");
        var text = DiscordToolArguments.Required(arguments, "text");
        if (text.Length > DiscordRestClient.MaxMessageLength)
            throw new DiscordToolException($"'text' exceeds {DiscordRestClient.MaxMessageLength} characters.");
        var replyTo = DiscordToolArguments.OptionalId(arguments, "replyToMessageId");
        var channel = await access.EnsureChannelAsync(caller, channelId, ct).ConfigureAwait(false);
        var sent = await rest.SendMessageAsync(channelId, text, replyTo, ct).ConfigureAwait(false);
        // The id Discord returned is the receipt: no id, no claim of delivery.
        return new { sent = true, messageId = sent.Id, channelId = channel.Id, serverId = channel.GuildId };
    }

    private static object View(DiscordMessage message) => new
    {
        id = message.Id,
        from = message.Author is null ? null : new { id = message.Author.Id, name = message.Author.DisplayName, bot = message.Author.Bot },
        text = message.Content,
        at = message.Timestamp,
        replyTo = message.MessageReference?.MessageId,
        mentions = message.Mentions?.Select(user => new { id = user.Id, name = user.DisplayName }),
    };
}
