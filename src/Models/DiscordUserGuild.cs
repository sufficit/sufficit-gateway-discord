using System.Globalization;
using Sufficit.Gateway.Discord.Permissions;

namespace Sufficit.Gateway.Discord.Models;

/// <summary>A server as seen by one person's OAuth token (<c>guilds</c> scope).</summary>
/// <param name="Permissions">That person's permission bit set in the server, as a decimal string.</param>
public sealed record DiscordUserGuild(string Id, string? Name = null, bool Owner = false, string? Permissions = null)
{
    /// <summary>True for the owner, an administrator, or someone who may manage the server.</summary>
    public bool Manages
    {
        get
        {
            if (Owner) return true;
            if (!ulong.TryParse(Permissions, NumberStyles.None, CultureInfo.InvariantCulture, out var bits)) return false;
            var permissions = (DiscordPermissions)bits;
            return permissions.HasFlag(DiscordPermissions.Administrator) || permissions.HasFlag(DiscordPermissions.ManageGuild);
        }
    }
}
