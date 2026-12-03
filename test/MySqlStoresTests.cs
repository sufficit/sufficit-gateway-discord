using MySqlConnector;
using Sufficit.Gateway.Discord.Assistant;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>
/// The MySQL stores against a real server. Runs only when <c>DISCORD_TEST_MYSQL</c> holds a
/// connection string to a disposable database; the schema file of the package is applied first.
/// </summary>
public sealed class MySqlStoresTests
{
    private static readonly string? Connection = Environment.GetEnvironmentVariable("DISCORD_TEST_MYSQL");

    private static async Task<DiscordAssistantOptions> PrepareAsync(int maxPending = 200)
    {
        var schema = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "Schema");
        await using var connection = new MySqlConnection(Connection);
        await connection.OpenAsync();
        foreach (var file in Directory.EnumerateFiles(schema, "*.sql").Order())
            await new MySqlCommand(await File.ReadAllTextAsync(file), connection).ExecuteNonQueryAsync();
        await new MySqlCommand("DELETE FROM disc_watch; DELETE FROM disc_pending; DELETE FROM disc_dm_invite; DELETE FROM disc_dm_route;", connection).ExecuteNonQueryAsync();
        return new DiscordAssistantOptions { ConnectionString = Connection!, MaxPendingPerPerson = maxPending };
    }

    [SkippableFact]
    public async Task Contact_invite_is_claimed_once_and_cannot_replace_an_active_route()
    {
        Skip.If(Connection is null, "DISCORD_TEST_MYSQL is not set.");
        var routes = new MySqlDiscordDmRoutes(await PrepareAsync());
        Assert.True(await routes.EnableAsync("1", default));
        var code = await routes.InviteAsync("1", default);
        var claims = await Task.WhenAll(routes.ClaimAsync("7", code, default), routes.ClaimAsync("8", code, default));
        Assert.Single(claims, claim => claim);
        var sender = claims[0] ? "7" : "8";
        Assert.Equal("1", await routes.OwnerAsync(sender, default));
        Assert.False(await routes.EnableAsync(sender, default));
        await routes.ReleaseAsync(sender, default);
        Assert.Null(await routes.OwnerAsync(sender, default));
    }

    [SkippableFact]
    public async Task Watch_list_is_replaced_per_person_and_read_per_server()
    {
        Skip.If(Connection is null, "DISCORD_TEST_MYSQL is not set.");
        var store = new MySqlDiscordWatchStore(await PrepareAsync(), TimeProvider.System);

        await store.SeenAsync("1", ["100", "300"], default);
        await store.SeenAsync("2", ["100"], default);
        await store.SeenAsync("1", ["100", "18446744073709551615"], default); // 300 dropped; largest id kept exact
        await store.SeenAsync("1", ["100", "18446744073709551615"], default); // idempotent

        Assert.Equal(["1", "2"], (await store.WatchedInAsync("100", default)).Order());
        Assert.Empty(await store.WatchedInAsync("300", default));
        Assert.Equal(["1"], await store.WatchedInAsync("18446744073709551615", default));

        await store.SeenAsync("1", [], default);
        Assert.Equal(["2"], await store.WatchedInAsync("100", default));
    }

    [SkippableFact]
    public async Task Pending_keeps_one_row_per_message_orders_bounds_and_acknowledges()
    {
        Skip.If(Connection is null, "DISCORD_TEST_MYSQL is not set.");
        var store = new MySqlDiscordAttentionStore(await PrepareAsync(maxPending: 2), TimeProvider.System);
        var now = DateTimeOffset.UtcNow;
        DiscordPendingItem Item(string id, DateTimeOffset at, string text = "olá, tudo bem? 👋") =>
            new(id, "mention", "100", "110", "7", "Ana", text, at);

        await store.AddAsync("1", Item("10", now.AddMinutes(-3)), default);
        await store.AddAsync("1", Item("10", now.AddMinutes(-3)), default); // replayed
        await store.AddAsync("1", Item("11", now.AddMinutes(-2)), default);
        await store.AddAsync("1", Item("12", now.AddMinutes(-1), new string('x', 5000)), default);
        await store.AddAsync("1", Item("9", now.AddDays(-30)), default);      // older than the retention
        await store.AddAsync("2", Item("12", now), default);                  // same message, another person

        var pending = await store.PendingAsync("1", default);
        Assert.Equal(["11", "12"], pending.Select(item => item.Id));          // newest two, oldest first
        Assert.Equal(400, pending[1].Excerpt.Length);
        Assert.Equal("Ana", pending[0].AuthorName);
        Assert.InRange((pending[0].At - now.AddMinutes(-2)).Duration(), TimeSpan.Zero, TimeSpan.FromSeconds(1));

        Assert.Equal(0, await store.AcknowledgeAsync("1", [], default));
        Assert.Equal(0, await store.AcknowledgeAsync("2", ["11"], default));  // not that person's item
        Assert.Equal(1, await store.AcknowledgeAsync("1", ["11"], default));
        Assert.Equal(2, await store.AcknowledgeAsync("1", null, default));    // 10 and 12; 9 already expired
        Assert.Empty(await store.PendingAsync("1", default));
        Assert.Single(await store.PendingAsync("2", default));
    }

    [SkippableFact]
    public async Task Ids_that_are_not_numbers_never_reach_a_statement()
    {
        Skip.If(Connection is null, "DISCORD_TEST_MYSQL is not set.");
        var options = await PrepareAsync();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new MySqlDiscordAttentionStore(options, TimeProvider.System).AcknowledgeAsync("1", ["1) OR (1=1"], default));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new MySqlDiscordWatchStore(options, TimeProvider.System).SeenAsync("1", ["100); DROP TABLE disc_watch; --"], default));
    }
}
