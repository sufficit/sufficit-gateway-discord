using System.Net;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Tests;

public sealed class DiscordUserClientTests
{
    [Fact]
    public async Task Uses_the_persons_bearer_token_and_reads_who_manages_what()
    {
        var http = new FakeHttpHandler()
            .Json("""{"id":"1","username":"owner"}""")
            .Json("""[{"id":"100","name":"Mine","owner":true,"permissions":"0"},{"id":"200","name":"Admin","permissions":"8"},{"id":"300","name":"Member","permissions":"1024"}]""");
        var client = new DiscordUserClient(new HttpClient(http), new DiscordOptions { BotToken = "bot-secret" });

        var user = await client.GetUserAsync("user-token");
        var guilds = await client.GetGuildsAsync("user-token");

        Assert.Equal("1", user!.Id);
        Assert.All(http.Requests, request => Assert.Equal("Bearer user-token", request.Authorization));
        Assert.Equal(["100", "200"], guilds.Where(guild => guild.Manages).Select(guild => guild.Id));
    }

    [Fact]
    public async Task Rejected_token_is_nobody()
    {
        var http = new FakeHttpHandler().Json("""{"message":"401: Unauthorized"}""", HttpStatusCode.Unauthorized);
        var client = new DiscordUserClient(new HttpClient(http), new DiscordOptions());
        Assert.Null(await client.GetUserAsync("expired"));
    }
}
