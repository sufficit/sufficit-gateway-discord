using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Sufficit.Gateway.Discord.Gateway;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordGatewayClientTests
{
    private const string Hello = """{"op":10,"d":{"heartbeat_interval":40}}""";
    private const string Ready = """{"op":0,"t":"READY","s":1,"d":{"session_id":"abc","resume_gateway_url":"wss://resume.example","user":{"id":"999"}}}""";

    private static GatewayHarness Start()
    {
        var options = new DiscordOptions
        {
            BotToken = "secret-token",
            GatewayUrl = "wss://first.example",
            MaxReconnectDelay = TimeSpan.FromMilliseconds(1),
        };
        var sockets = new FakeGatewaySocketFactory();
        var events = new RecordingEventHandler();
        var client = new DiscordGatewayClient(options, sockets, events, NullLogger<DiscordGatewayClient>.Instance);
        var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        return new GatewayHarness(client, sockets, events, stop, client.RunAsync(stop.Token));
    }

    private static async Task<FakeGatewaySocket> ReadyConnectionAsync(GatewayHarness harness)
    {
        var socket = await harness.Sockets.NextConnectionAsync();
        socket.Push(Hello);
        await socket.NextSentAsync();
        socket.Push(Ready);
        await harness.Events.NextAsync();
        return socket;
    }

    [Fact]
    public async Task Identifies_with_token_and_intents_then_delivers_events()
    {
        var harness = Start();
        var socket = await harness.Sockets.NextConnectionAsync();
        Assert.Equal("wss://first.example/?v=10&encoding=json", socket.Address!.ToString());
        socket.Push(Hello);

        using var identify = JsonDocument.Parse(await socket.NextSentAsync());
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());
        Assert.Equal("secret-token", identify.RootElement.GetProperty("d").GetProperty("token").GetString());
        Assert.Equal((int)(DiscordIntents.Guilds | DiscordIntents.GuildMessages | DiscordIntents.DirectMessages
            | DiscordIntents.MessageContent), identify.RootElement.GetProperty("d").GetProperty("intents").GetInt32());

        socket.Push(Ready);
        Assert.Equal(DiscordGatewayDispatch.Ready, (await harness.Events.NextAsync()).Type);
        Assert.Equal("999", harness.Client.Session.BotUserId);
        Assert.True(harness.Client.Connected);

        socket.Push("""{"op":0,"t":"MESSAGE_CREATE","s":2,"d":{"id":"50","channel_id":"5","guild_id":"100","content":"hi","author":{"id":"7"}}}""");
        var dispatch = await harness.Events.NextAsync();
        Assert.Equal("hi", dispatch.Read<DiscordMessage>()!.Content);
        Assert.Equal(2, harness.Client.Session.Sequence);

        harness.Stop.Cancel();
        await harness.Run;
    }

    [Fact]
    public async Task Heartbeats_carry_the_last_sequence()
    {
        var harness = Start();
        var socket = await ReadyConnectionAsync(harness);
        socket.Push("""{"op":11}""");
        string beat;
        do
        {
            beat = await socket.NextHeartbeatAsync();
            socket.Push("""{"op":11}""");
        } while (!beat.Contains("\"d\":1"));
        harness.Stop.Cancel();
        await harness.Run;
    }

    [Fact]
    public async Task Drop_resumes_on_the_resume_address_with_session_and_sequence()
    {
        var harness = Start();
        var first = await ReadyConnectionAsync(harness);
        first.Close(4000);

        var second = await harness.Sockets.NextConnectionAsync();
        Assert.Equal("wss://resume.example/?v=10&encoding=json", second.Address!.ToString());
        second.Push(Hello);
        using var resume = JsonDocument.Parse(await second.NextSentAsync());
        Assert.Equal(6, resume.RootElement.GetProperty("op").GetInt32());
        Assert.Equal("abc", resume.RootElement.GetProperty("d").GetProperty("session_id").GetString());
        Assert.Equal(1, resume.RootElement.GetProperty("d").GetProperty("seq").GetInt64());
        Assert.True(first.ClosedByClient);

        harness.Stop.Cancel();
        await harness.Run;
    }

    [Fact]
    public async Task Invalid_session_that_cannot_resume_identifies_again()
    {
        var harness = Start();
        var first = await ReadyConnectionAsync(harness);
        first.Push("""{"op":9,"d":false}""");

        var second = await harness.Sockets.NextConnectionAsync();
        Assert.Equal("wss://first.example/?v=10&encoding=json", second.Address!.ToString());
        second.Push(Hello);
        using var identify = JsonDocument.Parse(await second.NextSentAsync());
        Assert.Equal(2, identify.RootElement.GetProperty("op").GetInt32());

        harness.Stop.Cancel();
        await harness.Run;
    }

    [Fact]
    public async Task Missing_heartbeat_acknowledgement_reconnects()
    {
        var harness = Start();
        await ReadyConnectionAsync(harness); // never acknowledges a heartbeat
        var second = await harness.Sockets.NextConnectionAsync();
        Assert.Equal("wss://resume.example/?v=10&encoding=json", second.Address!.ToString());
        harness.Stop.Cancel();
        await harness.Run;
    }

    [Theory]
    [InlineData(4004)]
    [InlineData(4014)]
    public async Task Fatal_close_stops_instead_of_reconnecting(int code)
    {
        var harness = Start();
        var socket = await harness.Sockets.NextConnectionAsync();
        socket.Push(Hello);
        await socket.NextSentAsync();
        socket.Close(code);

        var error = await Assert.ThrowsAsync<DiscordGatewayFatalException>(() => harness.Run);
        Assert.Equal(code, error.CloseCode);
        Assert.DoesNotContain("secret-token", error.Message);
    }

    [Fact]
    public async Task Handler_failure_does_not_drop_the_connection()
    {
        var harness = Start();
        var socket = await ReadyConnectionAsync(harness);
        harness.Events.FailNext = true;
        socket.Push("""{"op":0,"t":"MESSAGE_CREATE","s":2,"d":{"id":"1","channel_id":"5"}}""");
        await harness.Events.NextAsync();
        socket.Push("""{"op":0,"t":"MESSAGE_CREATE","s":3,"d":{"id":"2","channel_id":"5"}}""");
        Assert.Equal(3, (await harness.Events.NextAsync()).Sequence);
        harness.Stop.Cancel();
        await harness.Run;
    }
}
