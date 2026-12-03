using System.Text.Json;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordPrivateTests
{
    private static object Message(string id, string sender, string text) =>
        new { id, channel_id = "900", author = new { id = sender, username = "contact" }, content = text };

    [Fact]
    public async Task Bot_inbox_accepts_only_bound_senders_and_scopes_replies()
    {
        using var host = new AssistantHost();
        Assert.Contains("integration_type=1", (await host.CallAsync("olga", "discord_dm_enable")).Text);
        await host.DispatchAsync("MESSAGE_CREATE", Message("71", "1", "from owner"));
        await host.DispatchAsync("MESSAGE_CREATE", Message("72", "7", "before binding"));
        var invite = await host.CallAsync("olga", "discord_dm_invite");
        var instruction = JsonDocument.Parse(invite.Text).RootElement.GetProperty("sendToBot").GetString()!;
        await host.DispatchAsync("MESSAGE_CREATE", Message("73", "7", instruction));
        await host.DispatchAsync("MESSAGE_CREATE", Message("74", "8", instruction));
        await host.DispatchAsync("MESSAGE_CREATE", Message("75", "8", "replayed invitation"));
        await host.DispatchAsync("MESSAGE_CREATE", Message("76", "7", "from contact"));
        var pending = (await host.CallAsync("olga", "discord_pending")).Text;
        Assert.Contains("from owner", pending);
        Assert.Contains("from contact", pending);
        Assert.DoesNotContain(instruction, pending);
        Assert.DoesNotContain("before binding", pending);
        Assert.DoesNotContain("replayed invitation", pending);
        Assert.DoesNotContain("from contact", (await host.CallAsync("rui", "discord_pending")).Text);
        var reply = new { messageId = "76", text = "answer" };
        Assert.True((await host.CallAsync("rui", "discord_dm_reply", reply)).IsError);
        Assert.False((await host.CallAsync("olga", "discord_dm_reply", reply)).IsError);
        Assert.Equal(("900", "answer", "76"), host.Discord.Sent.Last());
        await host.DispatchAsync("MESSAGE_CREATE", Message("77", "7", "genius desvincular"));
        Assert.True((await host.CallAsync("olga", "discord_dm_reply", reply)).IsError);
    }

    [Fact]
    public async Task Personal_share_is_scoped_to_invoker_and_selected_message()
    {
        using var host = new AssistantHost();
        await host.CallAsync("olga", "discord_dm_enable");
        host.Interactions.Json("{}").Json("{}").Json("{}");
        await host.DispatchAsync("READY", new { application = new { id = "555" } });
        var interaction = new
        {
            application_id = "555", type = 2, context = 2, id = "111", token = "test", channel_id = "900", user = new { id = "1" },
            authorizing_integration_owners = new Dictionary<string, string> { ["1"] = "1" },
            data = new { type = 3, name = "Enviar ao meu agente", target_id = "80", resolved = new
            {
                messages = new Dictionary<string, object> { ["80"] = Message("80", "2", "selected"), ["81"] = Message("81", "2", "other") }
            } }
        };
        await host.DispatchAsync("INTERACTION_CREATE", interaction);
        var pending = (await host.CallAsync("olga", "discord_pending")).Text;
        Assert.Contains("selected", pending);
        Assert.DoesNotContain("other", pending);
        Assert.DoesNotContain("selected", (await host.CallAsync("rui", "discord_pending")).Text);
        Assert.True((await host.CallAsync("olga", "discord_dm_reply", new { messageId = "80", text = "reply" })).IsError);
        Assert.Empty(host.Discord.HistoryReads);
        Assert.Contains("integration_types", host.Interactions.Requests[0].Body);
        Assert.Contains("64", host.Interactions.Requests[1].Body);
    }
}
