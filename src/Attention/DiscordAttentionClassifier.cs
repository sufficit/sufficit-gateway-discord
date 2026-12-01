using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Attention;

/// <summary>
/// Decides whether a new message is somebody wanting to talk to a watched person: a mention of
/// them, a reply to them, or a direct message to the bot. Messages written by bots (this one
/// included) and by the watched person themselves never count. <c>@everyone</c> does not count:
/// it addresses the whole server.
/// </summary>
public static class DiscordAttentionClassifier
{
    public static IReadOnlyList<DiscordAttention> Classify(DiscordMessage message,
        IReadOnlySet<string> watchedUserIds, bool directChannel = false)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(watchedUserIds);
        var author = message.Author;
        if (author is null || author.Bot) return [];

        if (directChannel)
            return [new DiscordAttention(DiscordAttentionKind.DirectMessage, author.Id, message)];

        var found = new List<DiscordAttention>();
        foreach (var mentioned in message.Mentions ?? [])
        {
            if (!watchedUserIds.Contains(mentioned.Id) || mentioned.Id == author.Id) continue;
            if (found.Any(item => item.UserId == mentioned.Id)) continue;
            // Discord lists the author of the answered message among the mentions when the reply
            // pings them; telling the two apart lets the reader say "answered you".
            var reply = message.ReferencedMessage?.Author?.Id == mentioned.Id;
            found.Add(new DiscordAttention(reply ? DiscordAttentionKind.Reply : DiscordAttentionKind.Mention,
                mentioned.Id, message));
        }

        // A reply with the ping switched off mentions nobody, and is still an answer to the person.
        var answered = message.ReferencedMessage?.Author?.Id;
        if (answered is not null && answered != author.Id && watchedUserIds.Contains(answered)
            && found.All(item => item.UserId != answered))
            found.Add(new DiscordAttention(DiscordAttentionKind.Reply, answered, message));
        return found;
    }
}
