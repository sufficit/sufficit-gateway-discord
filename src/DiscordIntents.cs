namespace Sufficit.Gateway.Discord;

/// <summary>Gateway intents (subset the library uses). Values are Discord's bit positions.</summary>
[Flags]
public enum DiscordIntents
{
    None = 0,
    Guilds = 1 << 0,
    /// <summary>Privileged.</summary>
    GuildMembers = 1 << 1,
    GuildMessages = 1 << 9,
    DirectMessages = 1 << 12,
    /// <summary>Privileged: without it, message text arrives empty unless the bot is mentioned.</summary>
    MessageContent = 1 << 15,
}
