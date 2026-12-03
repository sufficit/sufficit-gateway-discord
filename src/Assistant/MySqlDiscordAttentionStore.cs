using MySqlConnector;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary><see cref="IDiscordAttentionStore"/> over the <c>disc_pending</c> table (see <c>Schema/</c>).</summary>
public sealed class MySqlDiscordAttentionStore(DiscordAssistantOptions options, TimeProvider clock) : IDiscordAttentionStore
{
    public async Task AddAsync(string userId, DiscordPendingItem item, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);
        // INSERT IGNORE: a resumed gateway may replay a message, and the key keeps one row.
        await using (var insert = new MySqlCommand(
            "INSERT IGNORE INTO disc_pending (user_id, message_id, kind, server_id, channel_id, author_id, author_name, excerpt, at_utc) "
            + "VALUES (@user, @message, @kind, @server, @channel, @author, @name, @excerpt, @at)", connection))
        {
            insert.Parameters.AddWithValue("@user", DiscordSnowflake.Parse(userId));
            insert.Parameters.AddWithValue("@message", DiscordSnowflake.Parse(item.Id));
            insert.Parameters.AddWithValue("@kind", item.Kind);
            insert.Parameters.AddWithValue("@server", DiscordSnowflake.Parse(item.ServerId));
            insert.Parameters.AddWithValue("@channel", DiscordSnowflake.Parse(item.ChannelId));
            insert.Parameters.AddWithValue("@author", DiscordSnowflake.Parse(item.AuthorId));
            insert.Parameters.AddWithValue("@name", Limit(item.AuthorName, 100));
            insert.Parameters.AddWithValue("@excerpt", item.ServerId == "0" ? item.Excerpt : Limit(item.Excerpt, 400));
            insert.Parameters.AddWithValue("@at", item.At.UtcDateTime);
            await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        await using var expire = new MySqlCommand("DELETE FROM disc_pending WHERE user_id = @user AND at_utc < @oldest", connection);
        expire.Parameters.AddWithValue("@user", DiscordSnowflake.Parse(userId));
        expire.Parameters.AddWithValue("@oldest", (clock.GetUtcNow() - options.PendingRetention).UtcDateTime);
        await expire.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DiscordPendingItem>> PendingAsync(string userId, CancellationToken ct)
    {
        await using var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);
        await using var query = new MySqlCommand(
            "SELECT message_id, kind, server_id, channel_id, author_id, author_name, excerpt, at_utc FROM disc_pending "
            + "WHERE user_id = @user AND at_utc >= @oldest ORDER BY at_utc DESC, message_id DESC LIMIT @max", connection);
        query.Parameters.AddWithValue("@user", DiscordSnowflake.Parse(userId));
        query.Parameters.AddWithValue("@oldest", (clock.GetUtcNow() - options.PendingRetention).UtcDateTime);
        query.Parameters.AddWithValue("@max", Math.Max(1, options.MaxPendingPerPerson));
        var items = new List<DiscordPendingItem>();
        await using var reader = await query.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            items.Add(new DiscordPendingItem(DiscordSnowflake.Text(reader.GetValue(0)), reader.GetString(1),
                DiscordSnowflake.Text(reader.GetValue(2)), DiscordSnowflake.Text(reader.GetValue(3)),
                DiscordSnowflake.Text(reader.GetValue(4)), reader.GetString(5), reader.GetString(6),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc))));
        items.Reverse(); // the newest were selected; they are shown oldest first
        return items;
    }

    public async Task<int> AcknowledgeAsync(string userId, IReadOnlyCollection<string>? ids, CancellationToken ct)
    {
        if (ids is { Count: 0 }) return 0;
        await using var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct).ConfigureAwait(false);
        // Parsed as numbers first, so the list is digits and commas only.
        var only = ids is null ? "" : $" AND message_id IN ({string.Join(',', ids.Select(DiscordSnowflake.Parse).Distinct())})";
        await using var remove = new MySqlCommand($"DELETE FROM disc_pending WHERE user_id = @user{only}", connection);
        remove.Parameters.AddWithValue("@user", DiscordSnowflake.Parse(userId));
        return await remove.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private static string Limit(string value, int length) => value.Length > length ? value[..length] : value;
}
