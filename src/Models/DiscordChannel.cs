namespace Sufficit.Gateway.Discord.Models;

public sealed record DiscordChannel(string Id, DiscordChannelType Type = DiscordChannelType.GuildText,
    string? GuildId = null, string? Name = null, string? ParentId = null, string? Topic = null,
    int? Position = null)
{
    public bool IsDirect => Type is DiscordChannelType.DirectMessage or DiscordChannelType.GroupDirectMessage;

    public bool IsThread => Type is DiscordChannelType.AnnouncementThread or DiscordChannelType.PublicThread
        or DiscordChannelType.PrivateThread;

    /// <summary>True when messages can be read from it (text, announcement, thread or direct).</summary>
    public bool HasMessages => IsDirect || IsThread
        || Type is DiscordChannelType.GuildText or DiscordChannelType.GuildAnnouncement;
}
