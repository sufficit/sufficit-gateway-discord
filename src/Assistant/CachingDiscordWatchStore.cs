using System.Collections.Concurrent;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Remembers who is watched in each server for a short time. The collector asks once per incoming
/// message, and a busy server must not turn into one database query per message. The price is
/// that a person's first use takes effect within <see cref="DiscordAssistantOptions.WatchCacheLifetime"/>.
/// </summary>
public sealed class CachingDiscordWatchStore(IDiscordWatchStore inner, DiscordAssistantOptions options, TimeProvider clock)
    : IDiscordWatchStore
{
    private readonly ConcurrentDictionary<string, (IReadOnlySet<string> People, DateTimeOffset Expires)> _servers =
        new(StringComparer.Ordinal);

    public Task SeenAsync(string userId, IReadOnlyCollection<string> managedServerIds, CancellationToken ct) =>
        inner.SeenAsync(userId, managedServerIds, ct);

    public async Task<IReadOnlySet<string>> WatchedInAsync(string serverId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        if (_servers.TryGetValue(serverId, out var cached) && cached.Expires > now) return cached.People;
        var people = await inner.WatchedInAsync(serverId, ct).ConfigureAwait(false);
        _servers[serverId] = (people, now + options.WatchCacheLifetime);
        return people;
    }
}
