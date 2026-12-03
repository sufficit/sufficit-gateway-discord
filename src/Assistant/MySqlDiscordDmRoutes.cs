using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace Sufficit.Gateway.Discord.Assistant;

internal sealed class MySqlDiscordDmRoutes(DiscordAssistantOptions options) : IDiscordDmRoutes
{
    private async Task<MySqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new MySqlConnection(options.ConnectionString);
        await connection.OpenAsync(ct);
        return connection;
    }

    public async Task<string?> OwnerAsync(string sender, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await using var query = new MySqlCommand("SELECT owner FROM disc_dm_route WHERE sender=@sender", connection);
        query.Parameters.AddWithValue("@sender", DiscordSnowflake.Parse(sender));
        return await query.ExecuteScalarAsync(ct) is { } owner ? DiscordSnowflake.Text(owner) : null;
    }

    public async Task<bool> EnableAsync(string owner, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await using var insert = new MySqlCommand("INSERT IGNORE INTO disc_dm_route VALUES (@owner,@owner)", connection);
        insert.Parameters.AddWithValue("@owner", DiscordSnowflake.Parse(owner));
        return await insert.ExecuteNonQueryAsync(ct) == 1 || await OwnerAsync(owner, ct) == owner;
    }

    public async Task<string> InviteAsync(string owner, CancellationToken ct)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        await using var connection = await OpenAsync(ct);
        await using var expire = new MySqlCommand("DELETE FROM disc_dm_invite WHERE expires <= UTC_TIMESTAMP(6)", connection);
        await expire.ExecuteNonQueryAsync(ct);
        await using var insert = new MySqlCommand("INSERT INTO disc_dm_invite VALUES (@digest,@owner,UTC_TIMESTAMP(6) + INTERVAL 1 HOUR)", connection);
        insert.Parameters.AddWithValue("@digest", Digest(code));
        insert.Parameters.AddWithValue("@owner", DiscordSnowflake.Parse(owner));
        await insert.ExecuteNonQueryAsync(ct);
        return code;
    }

    public async Task<bool> ClaimAsync(string sender, string code, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using var read = new MySqlCommand("SELECT owner FROM disc_dm_invite WHERE digest=@digest AND expires > UTC_TIMESTAMP(6) FOR UPDATE", connection, tx);
        read.Parameters.AddWithValue("@digest", Digest(code));
        if (await read.ExecuteScalarAsync(ct) is not { } owner) return false;

        await using var bind = new MySqlCommand("INSERT IGNORE INTO disc_dm_route VALUES (@sender,@owner)", connection, tx);
        bind.Parameters.AddWithValue("@sender", DiscordSnowflake.Parse(sender));
        bind.Parameters.AddWithValue("@owner", owner);
        if (await bind.ExecuteNonQueryAsync(ct) != 1) return false;
        await using var consume = new MySqlCommand("DELETE FROM disc_dm_invite WHERE digest=@digest", connection, tx);
        consume.Parameters.AddWithValue("@digest", Digest(code));
        await consume.ExecuteNonQueryAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task ReleaseAsync(string sender, CancellationToken ct)
    {
        await using var connection = await OpenAsync(ct);
        await using var delete = new MySqlCommand("DELETE FROM disc_dm_route WHERE sender=@sender", connection);
        delete.Parameters.AddWithValue("@sender", DiscordSnowflake.Parse(sender));
        await delete.ExecuteNonQueryAsync(ct);
    }

    private static byte[] Digest(string code) => SHA256.HashData(Encoding.ASCII.GetBytes(code));
}
