using System.Globalization;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Permissions;

/// <summary>
/// Guild-level permissions of a member, from the guild's roles: the owner has everything, and the
/// rest is the union of the <c>@everyone</c> role (its id is the guild id) and the member's roles.
/// Channel overwrites are out of scope: the library only answers "does this person run the server".
/// </summary>
public static class DiscordPermissionCalculator
{
    public static DiscordPermissions Compute(DiscordGuild guild, DiscordGuildMember member)
    {
        ArgumentNullException.ThrowIfNull(guild);
        ArgumentNullException.ThrowIfNull(member);
        if (member.User is not null && !string.IsNullOrEmpty(guild.OwnerId)
            && string.Equals(member.User.Id, guild.OwnerId, StringComparison.Ordinal))
            return (DiscordPermissions)ulong.MaxValue;

        ulong bits = 0;
        foreach (var role in guild.Roles ?? [])
        {
            var held = string.Equals(role.Id, guild.Id, StringComparison.Ordinal)
                || (member.Roles?.Contains(role.Id, StringComparer.Ordinal) ?? false);
            if (held && ulong.TryParse(role.Permissions, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
                bits |= value;
        }
        return (DiscordPermissions)bits;
    }

    /// <summary>True for the owner, an administrator, or someone who may manage the server.</summary>
    public static bool ManagesGuild(DiscordGuild guild, DiscordGuildMember member)
    {
        var permissions = Compute(guild, member);
        return permissions.HasFlag(DiscordPermissions.Administrator)
            || permissions.HasFlag(DiscordPermissions.ManageGuild);
    }
}
