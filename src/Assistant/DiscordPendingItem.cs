namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Somebody wanting to talk to a watched person, kept until that person's agent acknowledges it.</summary>
/// <param name="Id">The message id.</param>
/// <param name="Kind"><c>mention</c> or <c>reply</c>.</param>
/// <param name="Excerpt">The beginning of the message text.</param>
public sealed record DiscordPendingItem(string Id, string Kind, string ServerId, string ChannelId, string AuthorId,
    string AuthorName, string Excerpt, DateTimeOffset At);
