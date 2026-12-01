namespace Sufficit.Gateway.Discord.Models;

/// <param name="Permissions">Permission bit set, as the decimal string Discord sends.</param>
public sealed record DiscordRole(string Id, string? Name = null, string? Permissions = null);
