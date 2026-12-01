namespace Sufficit.Gateway.Discord.Models;

/// <summary>Channel types the library distinguishes; other values pass through as numbers.</summary>
public enum DiscordChannelType
{
    GuildText = 0,
    DirectMessage = 1,
    GuildVoice = 2,
    GroupDirectMessage = 3,
    GuildCategory = 4,
    GuildAnnouncement = 5,
    AnnouncementThread = 10,
    PublicThread = 11,
    PrivateThread = 12,
    GuildForum = 15,
}
