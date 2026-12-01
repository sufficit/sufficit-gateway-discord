using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>Access tokens known to the fake Discord: token to person and their servers.</summary>
internal sealed class FakeDiscordUserClient : IDiscordUserClient
{
    public Dictionary<string, (DiscordUser User, List<DiscordUserGuild> Guilds)> Tokens { get; } = [];

    public Task<DiscordUser?> GetUserAsync(string accessToken, CancellationToken ct = default) =>
        Task.FromResult(Tokens.TryGetValue(accessToken, out var known) ? known.User : null);

    public Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<DiscordUserGuild>>(Tokens[accessToken].Guilds);
}
