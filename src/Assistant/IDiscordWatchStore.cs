namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Who is being watched, and where. A person enters when they first use the tools, with the
/// servers they run at that moment; every later use replaces the list. A mention only counts in a
/// server the mentioned person runs, so one company's server never feeds another person's inbox.
/// </summary>
public interface IDiscordWatchStore
{
    /// <summary>Replaces the servers this person is watched in.</summary>
    Task SeenAsync(string userId, IReadOnlyCollection<string> managedServerIds, CancellationToken ct);

    /// <summary>Watched people who run this server.</summary>
    Task<IReadOnlySet<string>> WatchedInAsync(string serverId, CancellationToken ct);
}
