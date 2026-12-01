namespace Sufficit.Gateway.Discord.Permissions;

/// <summary>Permission bits the library evaluates. Values are Discord's bit positions.</summary>
[Flags]
public enum DiscordPermissions : ulong
{
    None = 0,
    Administrator = 1UL << 3,
    ManageGuild = 1UL << 5,
}
