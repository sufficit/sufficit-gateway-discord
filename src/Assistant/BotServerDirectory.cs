using System.Collections.Concurrent;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Servers the bot is in, read from Discord and kept for a minute. A miss is checked again after
/// fifteen seconds at most, because the bot may have just been added.
/// </summary>
public sealed class BotServerDirectory(IDiscordRestClient rest, TimeProvider clock)
{
    private readonly ConcurrentDictionary<string, byte> _servers = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _refresh = new(1, 1);
    private DateTimeOffset _readAt = DateTimeOffset.MinValue;

    public async Task<bool> ContainsAsync(string serverId, CancellationToken ct)
    {
        var known = _servers.ContainsKey(serverId);
        await RefreshAsync(known ? TimeSpan.FromMinutes(1) : TimeSpan.FromSeconds(15), ct).ConfigureAwait(false);
        return _servers.ContainsKey(serverId);
    }

    private async Task RefreshAsync(TimeSpan window, CancellationToken ct)
    {
        if (clock.GetUtcNow() - _readAt < window) return;
        await _refresh.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (clock.GetUtcNow() - _readAt < window) return;
            var current = new HashSet<string>(StringComparer.Ordinal);
            string? after = null;
            while (true)
            {
                var page = await rest.GetGuildsAsync(after, ct).ConfigureAwait(false);
                foreach (var server in page) current.Add(server.Id);
                if (page.Count < 200) break;
                after = page[^1].Id;
            }
            foreach (var gone in _servers.Keys.Where(id => !current.Contains(id)).ToArray()) _servers.TryRemove(gone, out _);
            foreach (var id in current) _servers[id] = 0;
            _readAt = clock.GetUtcNow();
        }
        finally
        {
            _refresh.Release();
        }
    }
}
