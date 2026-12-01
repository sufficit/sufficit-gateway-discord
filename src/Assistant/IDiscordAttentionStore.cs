namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Pending items per person, bounded in count and age.</summary>
public interface IDiscordAttentionStore
{
    /// <summary>Adds an item; adding the same message twice for one person keeps one.</summary>
    Task AddAsync(string userId, DiscordPendingItem item, CancellationToken ct);

    /// <summary>The person's pending items, oldest first.</summary>
    Task<IReadOnlyList<DiscordPendingItem>> PendingAsync(string userId, CancellationToken ct);

    /// <summary>Removes the given items (or all of them when <paramref name="ids"/> is null); returns how many went.</summary>
    Task<int> AcknowledgeAsync(string userId, IReadOnlyCollection<string>? ids, CancellationToken ct);
}
