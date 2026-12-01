using System.Collections.Concurrent;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Watch list kept in the process: for tests and single-process development only.</summary>
public sealed class InMemoryDiscordWatchStore : IDiscordWatchStore
{
    private readonly ConcurrentDictionary<string, HashSet<string>> _people = new(StringComparer.Ordinal);

    public Task SeenAsync(string userId, IReadOnlyCollection<string> managedServerIds, CancellationToken ct)
    {
        _people[userId] = managedServerIds.ToHashSet(StringComparer.Ordinal);
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> WatchedInAsync(string serverId, CancellationToken ct) =>
        Task.FromResult<IReadOnlySet<string>>(_people.Where(person => person.Value.Contains(serverId))
            .Select(person => person.Key).ToHashSet(StringComparer.Ordinal));
}
