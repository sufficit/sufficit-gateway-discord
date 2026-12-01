namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Settings of the assistant layer: the tools an agent gets and the pending inbox behind them.</summary>
public sealed class DiscordAssistantOptions
{
    /// <summary>Application (client) id of the bot; used only to build the add-to-server link.</summary>
    public string ApplicationId { get; set; } = string.Empty;

    /// <summary>
    /// Permissions asked when the bot is added to a server: View Channels, Send Messages, Read
    /// Message History and Send Messages in Threads.
    /// </summary>
    public string InvitePermissions { get; set; } = "274877975552";

    /// <summary>Most pending items shown per person; the oldest are left out.</summary>
    public int MaxPendingPerPerson { get; set; } = 200;

    /// <summary>Pending items older than this are dropped.</summary>
    public TimeSpan PendingRetention { get; set; } = TimeSpan.FromDays(14);

    /// <summary>Characters of a message kept in a pending item.</summary>
    public int ExcerptLength { get; set; } = 300;

    /// <summary>How long a person's identity and managed servers are trusted before asking Discord again.</summary>
    public TimeSpan CallerCacheLifetime { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>How long the collector trusts its copy of who is watched in a server.</summary>
    public TimeSpan WatchCacheLifetime { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>MySQL/MariaDB connection string of the database holding the <c>disc_</c> tables.</summary>
    public string ConnectionString { get; set; } = string.Empty;
}
