namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Pending inbox kept in the process: for tests and single-process development only.</summary>
public sealed class InMemoryDiscordAttentionStore(DiscordAssistantOptions options, TimeProvider clock) : IDiscordAttentionStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<DiscordPendingItem>> _people = new(StringComparer.Ordinal);

    public Task AddAsync(string userId, DiscordPendingItem item, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_people.TryGetValue(userId, out var items)) _people[userId] = items = [];
            if (items.All(existing => existing.Id != item.Id)) items.Add(item);
        }
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<DiscordPendingItem>> PendingAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_people.TryGetValue(userId, out var items)) return Task.FromResult<IReadOnlyList<DiscordPendingItem>>([]);
            var oldest = clock.GetUtcNow() - options.PendingRetention;
            items.RemoveAll(item => item.At < oldest);
            return Task.FromResult<IReadOnlyList<DiscordPendingItem>>(
                [.. items.OrderBy(item => item.At).TakeLast(options.MaxPendingPerPerson)]);
        }
    }

    public Task<int> AcknowledgeAsync(string userId, IReadOnlyCollection<string>? ids, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_people.TryGetValue(userId, out var items)) return Task.FromResult(0);
            var removed = ids is null ? items.Count : items.RemoveAll(item => ids.Contains(item.Id));
            if (ids is null) items.Clear();
            return Task.FromResult(removed);
        }
    }
}
