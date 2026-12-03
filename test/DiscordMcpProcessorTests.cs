using System.Text.Json;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordMcpProcessorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("unknown-token")]
    public async Task Without_a_token_discord_accepts_nothing_is_served(string? token)
    {
        using var host = new AssistantHost();
        var response = await host.PostAsync(token, new { jsonrpc = "2.0", id = 1, method = "tools/list" });
        Assert.Equal(401, response.StatusCode);
        Assert.Equal("Bearer", response.Headers["WWW-Authenticate"]);
        Assert.DoesNotContain("discord_", response.Body);
    }

    [Fact]
    public async Task Initialize_and_tool_list_follow_the_protocol()
    {
        using var host = new AssistantHost();
        var initialize = await host.PostAsync("olga", new
        {
            jsonrpc = "2.0", id = "a", method = "initialize", @params = new { protocolVersion = "2025-03-26" },
        });
        using var hello = JsonDocument.Parse(initialize.Body!);
        Assert.Equal("a", hello.RootElement.GetProperty("id").GetString());
        Assert.Equal("2025-03-26", hello.RootElement.GetProperty("result").GetProperty("protocolVersion").GetString());
        Assert.True(initialize.Headers.ContainsKey("mcp-session-id"));

        var notified = await host.PostAsync("olga", new { jsonrpc = "2.0", method = "notifications/initialized" });
        Assert.Equal(202, notified.StatusCode);
        Assert.Null(notified.Body);

        var list = await host.PostAsync("olga", new { jsonrpc = "2.0", id = 2, method = "tools/list" });
        using var tools = JsonDocument.Parse(list.Body!);
        var names = tools.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray()
            .Select(tool => tool.GetProperty("name").GetString()!).ToArray();
        Assert.Equal(["discord_servers", "discord_channels", "discord_read", "discord_pending",
            "discord_pending_acknowledge", "discord_send", "discord_dm_enable", "discord_dm_invite", "discord_dm_reply"], names);
    }

    [Fact]
    public async Task Unknown_method_unknown_tool_and_broken_json_are_rpc_errors()
    {
        using var host = new AssistantHost();
        Assert.Contains("-32601", (await host.PostAsync("olga", new { jsonrpc = "2.0", id = 1, method = "resources/list" })).Body);
        Assert.Contains("-32602", (await host.PostAsync("olga", new
        {
            jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = "discord_delete_server" },
        })).Body);
        Assert.Equal(400, (await host.PostAsync("olga", "not a message")).StatusCode);
    }
}
