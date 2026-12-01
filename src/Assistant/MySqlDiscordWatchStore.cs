using MySqlConnector;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary><see cref="IDiscordWatchStore"/> over the <c>disc_watch</c> table (see <c>Schema/</c>).</summary>
public sealed class MySqlDiscordWatchStore(DiscordAssistantOptions options, TimeProvider clock) : IDiscordWatchStore
{
    public async Task SeenAsync(string userId, IReadOnlyCollection<string> managedServerIds, CancellationToken ct)
    {
        var user = DiscordSnowflake.Parse(userId);
        var servers = managedServerIds.Select(DiscordSnowflake.Parse).Distinct().ToArray();
        await using var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);

        // The ids were parsed as numbers above, so the list below is digits and commas only.
        var keep = servers.Length == 0 ? "" : $" AND server_id NOT IN ({string.Join(',', servers)})";
        await using (var remove = new MySqlCommand($"DELETE FROM disc_watch WHERE user_id = @user{keep}", connection, transaction))
        {
            remove.Parameters.AddWithValue("@user", user);
            await remove.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        foreach (var server in servers)
        {
            await using var upsert = new MySqlCommand(
                "INSERT INTO disc_watch (user_id, server_id, seen_at_utc) VALUES (@user, @server, @now) "
                + "ON DUPLICATE KEY UPDATE seen_at_utc = VALUES(seen_at_utc)", connection, transaction);
            upsert.Parameters.AddWithValue("@user", user);
            upsert.Parameters.AddWithValue("@server", server);
            upsert.Parameters.AddWithValue("@now", clock.GetUtcNow().UtcDateTime);
            await upsert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        await transaction.CommitAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlySet<string>> WatchedInAsync(string serverId, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var query = new MySqlCommand("SELECT user_id FROM disc_watch WHERE server_id = @server", connection);
        query.Parameters.AddWithValue("@server", DiscordSnowflake.Parse(serverId));
        var people = new HashSet<string>(StringComparer.Ordinal);
        await using var reader = await query.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false)) people.Add(DiscordSnowflake.Text(reader.GetValue(0)));
        return people;
    }
}
