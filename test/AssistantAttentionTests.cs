using System.Text.Json;
using Sufficit.Gateway.Discord.Assistant;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class AssistantAttentionTests
{
    private static object Mention(string id, string serverId, string channelId, string mentionedId, string text = "can we talk?") => new
    {
        id, channel_id = channelId, guild_id = serverId, content = text,
        author = new { id = "7", username = "ana", global_name = "Ana" },
        mentions = new[] { new { id = mentionedId } },
        timestamp = DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task Mention_in_an_own_server_becomes_pending_and_can_be_acknowledged()
    {
        using var host = new AssistantHost();
        await host.CallAsync("olga", "discord_servers"); // first use starts the watch
        await host.DispatchAsync("MESSAGE_CREATE", Mention("50", "100", "110", "1"));
        await host.DispatchAsync("MESSAGE_CREATE", Mention("50", "100", "110", "1")); // replayed after a resume

        var (_, text) = await host.CallAsync("olga", "discord_pending");
        using var document = JsonDocument.Parse(text);
        var item = Assert.Single(document.RootElement.GetProperty("pending").EnumerateArray());
        Assert.Equal("mention", item.GetProperty("kind").GetString());
        Assert.Equal("Ana", item.GetProperty("from").GetProperty("name").GetString());
        Assert.Equal("Olga Co", item.GetProperty("server").GetProperty("name").GetString());

        Assert.Contains("\"acknowledged\":1", (await host.CallAsync("olga", "discord_pending_acknowledge", new { ids = new[] { "50" } })).Text);
        Assert.Contains("\"pending\":[]", (await host.CallAsync("olga", "discord_pending")).Text);
    }

    [Fact]
    public async Task Nothing_is_collected_before_first_use_or_outside_servers_the_person_runs()
    {
        using var host = new AssistantHost();
        await host.DispatchAsync("MESSAGE_CREATE", Mention("40", "100", "110", "1")); // Olga not watched yet
        await host.CallAsync("olga", "discord_servers");
        await host.CallAsync("rui", "discord_servers");
        await host.DispatchAsync("MESSAGE_CREATE", Mention("41", "300", "310", "1")); // she does not run 300
        await host.DispatchAsync("MESSAGE_CREATE", Mention("42", "200", "210", "1")); // Rui's server mentions her
        await host.DispatchAsync("MESSAGE_CREATE", Mention("43", "200", "210", "2")); // Rui, in his own server

        Assert.Contains("\"pending\":[]", (await host.CallAsync("olga", "discord_pending")).Text);
        var (_, rui) = await host.CallAsync("rui", "discord_pending");
        using var document = JsonDocument.Parse(rui);
        Assert.Equal("43", Assert.Single(document.RootElement.GetProperty("pending").EnumerateArray()).GetProperty("id").GetString());
    }

    [Fact]
    public async Task One_person_cannot_acknowledge_anothers_items()
    {
        using var host = new AssistantHost();
        await host.CallAsync("olga", "discord_servers");
        await host.DispatchAsync("MESSAGE_CREATE", Mention("50", "100", "110", "1"));
        Assert.Contains("\"acknowledged\":0", (await host.CallAsync("rui", "discord_pending_acknowledge", new { all = true })).Text);
        Assert.Contains("\"id\":\"50\"", (await host.CallAsync("olga", "discord_pending")).Text);
    }

    [Fact]
    public async Task Excerpt_is_bounded()
    {
        using var host = new AssistantHost();
        await host.CallAsync("olga", "discord_servers");
        await host.DispatchAsync("MESSAGE_CREATE", Mention("50", "100", "110", "1", new string('x', 5000)));
        using var document = JsonDocument.Parse((await host.CallAsync("olga", "discord_pending")).Text);
        Assert.Equal(300, document.RootElement.GetProperty("pending")[0].GetProperty("excerpt").GetString()!.Length);
    }

    [Fact]
    public async Task Inbox_leaves_out_what_is_too_old_or_too_much()
    {
        var options = new DiscordAssistantOptions { MaxPendingPerPerson = 2 };
        var inbox = new InMemoryDiscordAttentionStore(options, TimeProvider.System);
        await inbox.AddAsync("1", new DiscordPendingItem("1", "mention", "100", "110", "7", "Ana", "old", DateTimeOffset.UtcNow.AddDays(-30)), default);
        foreach (var id in new[] { "2", "3", "4" })
            await inbox.AddAsync("1", new DiscordPendingItem(id, "mention", "100", "110", "7", "Ana", "new", DateTimeOffset.UtcNow.AddSeconds(int.Parse(id))), default);

        Assert.Equal(["3", "4"], (await inbox.PendingAsync("1", default)).Select(item => item.Id));
    }

    [Fact]
    public async Task Messages_from_bots_and_plain_chatter_are_ignored()
    {
        using var host = new AssistantHost();
        await host.CallAsync("olga", "discord_servers");
        await host.DispatchAsync("MESSAGE_CREATE", new
        {
            id = "60", channel_id = "110", guild_id = "100", content = "ping",
            author = new { id = "9", username = "other-bot", bot = true }, mentions = new[] { new { id = "1" } },
        });
        await host.DispatchAsync("MESSAGE_CREATE", new
        {
            id = "61", channel_id = "110", guild_id = "100", content = "good morning", author = new { id = "7", username = "ana" },
        });
        Assert.Contains("\"pending\":[]", (await host.CallAsync("olga", "discord_pending")).Text);
    }
}
