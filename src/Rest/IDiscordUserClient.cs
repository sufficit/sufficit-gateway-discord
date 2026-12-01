using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Rest;

/// <summary>
/// Calls made with a person's OAuth access token (scopes <c>identify</c> and <c>guilds</c>), to
/// learn who they are and which servers they run. The token is used once per call and never kept.
/// </summary>
public interface IDiscordUserClient
{
    /// <summary>The token's owner; null when Discord rejects the token.</summary>
    Task<DiscordUser?> GetUserAsync(string accessToken, CancellationToken ct = default);

    /// <summary>Servers the token's owner is in, with their permissions there.</summary>
    Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct = default);
}
