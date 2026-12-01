namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>What a resume needs; kept across connections of one <see cref="DiscordGatewayClient"/>.</summary>
public sealed class DiscordGatewaySession
{
    public string? SessionId { get; private set; }
    public string? ResumeUrl { get; private set; }
    public long? Sequence { get; private set; }

    /// <summary>The bot's own user id, known after the first READY.</summary>
    public string? BotUserId { get; private set; }

    public bool CanResume => SessionId is not null && Sequence is not null;

    internal void Started(string sessionId, string? resumeUrl, string? botUserId)
    {
        SessionId = sessionId;
        ResumeUrl = string.IsNullOrWhiteSpace(resumeUrl) ? null : resumeUrl;
        BotUserId = botUserId ?? BotUserId;
    }

    internal void Seen(long sequence) => Sequence = sequence;

    internal void Reset()
    {
        SessionId = null;
        ResumeUrl = null;
        Sequence = null;
    }
}
