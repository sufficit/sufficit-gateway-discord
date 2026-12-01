using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Identifies the caller by asking Discord who owns the presented access token and which servers
/// they run. Nothing else about the caller is trusted. Answers are cached briefly under a hash of
/// the token; the token itself is never stored or logged.
/// </summary>
public sealed class DiscordCallerResolver(IDiscordUserClient users, IDiscordWatchStore watch,
    DiscordAssistantOptions options, TimeProvider clock) : IDiscordCallerResolver
{
    private const int MaxCached = 2000;
    private readonly ConcurrentDictionary<string, (DiscordCaller Caller, DateTimeOffset Expires)> _cache = new();
    private readonly ConcurrentDictionary<string, string> _recorded = new(StringComparer.Ordinal);

    public async Task<DiscordCaller?> ResolveAsync(string accessToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(accessToken)) return null;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(accessToken)));
        var now = clock.GetUtcNow();
        if (_cache.TryGetValue(key, out var cached) && cached.Expires > now) return cached.Caller;

        var user = await users.GetUserAsync(accessToken, ct).ConfigureAwait(false);
        if (user is null)
        {
            _cache.TryRemove(key, out _);
            return null;
        }
        var managed = (await users.GetGuildsAsync(accessToken, ct).ConfigureAwait(false))
            .Where(guild => guild.Manages)
            .ToDictionary(guild => guild.Id, guild => guild.Name ?? guild.Id, StringComparer.Ordinal);
        var caller = new DiscordCaller(user.Id, user.DisplayName, managed);

        if (_cache.Count >= MaxCached)
            foreach (var entry in _cache.Where(entry => entry.Value.Expires <= now).ToArray())
                _cache.TryRemove(entry.Key, out _);
        if (_cache.Count < MaxCached) _cache[key] = (caller, now + options.CallerCacheLifetime);

        // From here on, mentions of this person in the servers they run are collected. The list is
        // written only when it changed since this process last wrote it.
        var servers = string.Join(',', managed.Keys.Order(StringComparer.Ordinal));
        if (!_recorded.TryGetValue(caller.UserId, out var known) || known != servers)
        {
            await watch.SeenAsync(caller.UserId, managed.Keys.ToArray(), ct).ConfigureAwait(false);
            if (_recorded.Count < MaxCached) _recorded[caller.UserId] = servers;
        }
        return caller;
    }
}
