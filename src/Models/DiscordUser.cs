namespace Sufficit.Gateway.Discord.Models;

public sealed record DiscordUser(string Id, string? Username = null, string? GlobalName = null, bool Bot = false)
{
    /// <summary>The name people see: the display name when set, else the account name.</summary>
    public string DisplayName => !string.IsNullOrWhiteSpace(GlobalName) ? GlobalName : Username ?? Id;
}
