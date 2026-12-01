using System.Net;
using System.Text.Json;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordRestClientTests
{
    private static (DiscordRestClient Client, FakeHttpHandler Http) Create(Action<DiscordOptions>? configure = null)
    {
        var options = new DiscordOptions { BotToken = "secret-token" };
        configure?.Invoke(options);
        var http = new FakeHttpHandler();
        return (new DiscordRestClient(new HttpClient(http), options), http);
    }

    [Fact]
    public async Task Reads_messages_with_bot_authorization_and_clamped_limit()
    {
        var (client, http) = Create();
        http.Json("""[{"id":"9","channel_id":"5","content":"hi","author":{"id":"7","username":"ana","global_name":"Ana"},"mentions":[{"id":"1"}],"timestamp":"2026-12-01T10:00:00+00:00"}]""");

        var messages = await client.GetMessagesAsync("5", new DiscordMessageQuery(Limit: 500, Before: "8"));

        var request = Assert.Single(http.Requests);
        Assert.Equal("https://discord.com/api/v10/channels/5/messages?limit=100&before=8", request.Url);
        Assert.Equal("Bot secret-token", request.Authorization);
        var message = Assert.Single(messages);
        Assert.Equal("Ana", message.Author!.DisplayName);
        Assert.Equal("1", Assert.Single(message.Mentions!).Id);
        Assert.Equal(2026, message.Timestamp!.Value.Year);
    }

    [Fact]
    public async Task Send_never_parses_mentions_and_references_the_answered_message()
    {
        var (client, http) = Create();
        http.Json("""{"id":"10","channel_id":"5"}""");

        await client.SendMessageAsync("5", "@everyone hello", replyToMessageId: "9");

        using var body = JsonDocument.Parse(http.Requests[0].Body!);
        Assert.Equal(0, body.RootElement.GetProperty("allowed_mentions").GetProperty("parse").GetArrayLength());
        Assert.True(body.RootElement.GetProperty("allowed_mentions").GetProperty("replied_user").GetBoolean());
        Assert.Equal("9", body.RootElement.GetProperty("message_reference").GetProperty("message_id").GetString());
    }

    [Fact]
    public async Task Send_refuses_empty_and_oversized_text_before_calling_discord()
    {
        var (client, http) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() => client.SendMessageAsync("5", " "));
        await Assert.ThrowsAsync<ArgumentException>(() => client.SendMessageAsync("5", new string('a', 2001)));
        Assert.Empty(http.Requests);
    }

    [Theory]
    [InlineData("12/../../users/@me")]
    [InlineData("abc")]
    [InlineData("")]
    public async Task Ids_that_are_not_numbers_never_reach_the_path(string id)
    {
        var (client, http) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() => client.GetChannelAsync(id));
        Assert.Empty(http.Requests);
    }

    [Fact]
    public async Task Rate_limit_waits_and_retries()
    {
        var (client, http) = Create();
        http.Json("""{"retry_after":0.01,"global":false}""", HttpStatusCode.TooManyRequests)
            .Json("""{"id":"1","username":"bot","bot":true}""");

        var user = await client.GetCurrentUserAsync();

        Assert.Equal(2, http.Requests.Count);
        Assert.True(user.Bot);
    }

    [Fact]
    public async Task Rate_limit_longer_than_the_bound_fails_instead_of_waiting()
    {
        var (client, http) = Create(options => options.MaxRateLimitDelay = TimeSpan.FromMilliseconds(5));
        http.Json("""{"retry_after":60}""", HttpStatusCode.TooManyRequests);

        var error = await Assert.ThrowsAsync<DiscordApiException>(() => client.GetCurrentUserAsync());

        Assert.Equal(HttpStatusCode.TooManyRequests, error.StatusCode);
        Assert.Single(http.Requests);
    }

    [Fact]
    public async Task Missing_member_is_null_and_other_failures_carry_discord_code_without_the_token()
    {
        var (client, http) = Create();
        http.Json("""{"code":10007,"message":"Unknown Member"}""", HttpStatusCode.NotFound)
            .Json("""{"code":50001,"message":"Missing Access"}""", HttpStatusCode.Forbidden);

        Assert.Null(await client.GetGuildMemberAsync("1", "2"));
        var error = await Assert.ThrowsAsync<DiscordApiException>(() => client.GetGuildChannelsAsync("1"));

        Assert.Equal(50001, error.DiscordCode);
        Assert.True(error.IsAccessDenied);
        Assert.DoesNotContain("secret-token", error.Message);
    }

    [Fact]
    public async Task Unconfigured_token_fails_before_any_request()
    {
        var (client, http) = Create(options => options.BotToken = "");
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetCurrentUserAsync());
        Assert.Empty(http.Requests);
    }
}
