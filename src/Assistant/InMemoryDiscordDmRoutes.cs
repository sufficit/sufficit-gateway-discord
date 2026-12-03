using System.Security.Cryptography;

namespace Sufficit.Gateway.Discord.Assistant;

internal sealed class InMemoryDiscordDmRoutes(TimeProvider clock) : IDiscordDmRoutes
{
    private readonly Dictionary<string, string> routes = [];
    private readonly Dictionary<string, (string Owner, DateTimeOffset Expires)> invites = [];
    private readonly object gate = new();

    public Task<string?> OwnerAsync(string sender, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(routes.GetValueOrDefault(sender));
    }

    public Task<bool> EnableAsync(string owner, CancellationToken ct)
    {
        lock (gate) return Task.FromResult(routes.TryAdd(owner, owner) || routes[owner] == owner);
    }

    public Task<string> InviteAsync(string owner, CancellationToken ct)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        lock (gate)
        {
            foreach (var expired in invites.Where(x => x.Value.Expires <= clock.GetUtcNow()).ToArray())
                invites.Remove(expired.Key);
            invites.Add(code, (owner, clock.GetUtcNow().AddHours(1)));
        }
        return Task.FromResult(code);
    }

    public Task<bool> ClaimAsync(string sender, string code, CancellationToken ct)
    {
        lock (gate)
        {
            if (!invites.TryGetValue(code, out var invite) || invite.Expires <= clock.GetUtcNow() ||
                !routes.TryAdd(sender, invite.Owner)) return Task.FromResult(false);
            invites.Remove(code);
            return Task.FromResult(true);
        }
    }

    public Task ReleaseAsync(string sender, CancellationToken ct)
    {
        lock (gate) routes.Remove(sender);
        return Task.CompletedTask;
    }
}
