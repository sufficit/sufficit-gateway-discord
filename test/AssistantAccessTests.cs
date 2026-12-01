using System.Text.Json;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class AssistantAccessTests
{
    [Fact]
    public async Task Servers_lists_only_what_the_person_runs_with_a_link_for_the_unconnected()
    {
        using var host = new AssistantHost();
        var (_, olga) = await host.CallAsync("olga", "discord_servers");
        using var mine = JsonDocument.Parse(olga);
        var only = Assert.Single(mine.RootElement.GetProperty("servers").EnumerateArray());
        Assert.Equal("100", only.GetProperty("id").GetString());
        Assert.True(only.GetProperty("connected").GetBoolean());

        var (_, rui) = await host.CallAsync("rui", "discord_servers");
        using var his = JsonDocument.Parse(rui);
        var lab = his.RootElement.GetProperty("servers").EnumerateArray().Single(server => server.GetProperty("id").GetString() == "400");
        Assert.False(lab.GetProperty("connected").GetBoolean());
        var url = lab.GetProperty("addUrl").GetString()!;
        Assert.Contains("client_id=555", url);
        Assert.Contains("guild_id=400", url);
        Assert.Contains("scope=bot", url);
    }

    [Fact]
    public async Task Channels_and_threads_of_an_own_server_are_listed_with_their_category()
    {
        using var host = new AssistantHost();
        host.Discord.Channels["110"] = host.Discord.Channels["110"] with { ParentId = "111" };
        var (error, text) = await host.CallAsync("olga", "discord_channels", new { serverId = "100" });
        Assert.False(error);
        using var document = JsonDocument.Parse(text);
        var channel = Assert.Single(document.RootElement.GetProperty("channels").EnumerateArray());
        Assert.Equal("Team", channel.GetProperty("category").GetString());
        Assert.Equal("112", Assert.Single(document.RootElement.GetProperty("threads").EnumerateArray()).GetProperty("id").GetString());
    }

    [Theory]
    [InlineData("olga", "210")] // another person's server
    [InlineData("olga", "310")] // a server she is in but does not run
    [InlineData("rui", "410")]  // his server, but the bot is not in it
    [InlineData("olga", "900")] // a direct channel
    [InlineData("olga", "123")] // nothing at all
    public async Task Reading_and_sending_outside_own_connected_servers_is_refused_the_same_way(string token, string channelId)
    {
        using var host = new AssistantHost();
        var read = await host.CallAsync(token, "discord_read", new { channelId });
        var send = await host.CallAsync(token, "discord_send", new { channelId, text = "hi" });
        Assert.True(read.IsError);
        Assert.True(send.IsError);
        Assert.Equal("That server or channel is not connected to your account.", read.Text);
        Assert.Equal(read.Text, send.Text);
        Assert.Empty(host.Discord.HistoryReads);
        Assert.Empty(host.Discord.Sent);
    }

    [Fact]
    public async Task Listing_channels_of_a_foreign_server_is_refused()
    {
        using var host = new AssistantHost();
        Assert.True((await host.CallAsync("olga", "discord_channels", new { serverId = "200" })).IsError);
    }

    [Fact]
    public async Task Read_returns_the_conversation_oldest_first()
    {
        using var host = new AssistantHost();
        host.Discord.Messages["110"] =
        [
            new DiscordMessage("52", "110", new DiscordUser("7", "ana", "Ana"), "second"),
            new DiscordMessage("51", "110", new DiscordUser("7", "ana", "Ana"), "first"),
        ];
        var (error, text) = await host.CallAsync("olga", "discord_read", new { channelId = "110" });
        Assert.False(error);
        using var document = JsonDocument.Parse(text);
        Assert.Equal(["first", "second"], document.RootElement.GetProperty("messages").EnumerateArray()
            .Select(message => message.GetProperty("text").GetString()));
    }

    [Fact]
    public async Task Send_delivers_and_returns_the_message_id_as_receipt()
    {
        using var host = new AssistantHost();
        var (error, text) = await host.CallAsync("olga", "discord_send", new { channelId = "112", text = "on it", replyToMessageId = "51" });
        Assert.False(error);
        Assert.Contains("\"messageId\":\"7000\"", text);
        Assert.Equal(("112", "on it", "51"), Assert.Single(host.Discord.Sent));
    }

    [Theory]
    [InlineData("11/../210")]
    [InlineData("abc")]
    public async Task Ids_that_are_not_numbers_are_refused(string channelId)
    {
        using var host = new AssistantHost();
        Assert.True((await host.CallAsync("olga", "discord_read", new { channelId })).IsError);
        Assert.Empty(host.Discord.HistoryReads);
    }
}
