using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sufficit.Gateway.Discord.Assistant;
using Sufficit.Gateway.Discord.Gateway;
using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>
/// The assistant layer (API side and collector, sharing in-memory stores) over a fake Discord.
/// Two people: Olga (token <c>olga</c>, id 1) owns server 100 and is a plain member of 300; Rui
/// (token <c>rui</c>, id 2) administers 200 and 400. The bot is in 100, 200 and 300, not in 400.
/// </summary>
internal sealed class AssistantHost : IDisposable
{
    private readonly ServiceProvider _services;

    public FakeDiscordRestClient Discord { get; } = new();
    public FakeDiscordUserClient People { get; } = new();

    public FakeHttpHandler Interactions { get; } = new();

    public AssistantHost()
    {
        People.Tokens["olga"] = (new DiscordUser("1", "olga", "Olga"),
            [new DiscordUserGuild("100", "Olga Co", Owner: true), new DiscordUserGuild("300", "Community", Permissions: "1024")]);
        People.Tokens["rui"] = (new DiscordUser("2", "rui", "Rui"),
            [new DiscordUserGuild("200", "Rui Ltd", Permissions: "8"), new DiscordUserGuild("400", "Rui Lab", Permissions: "32")]);
        Discord.BotServers.AddRange([new DiscordGuild("100"), new DiscordGuild("200"), new DiscordGuild("300")]);
        Discord.Channels["110"] = new DiscordChannel("110", GuildId: "100", Name: "general");
        Discord.Channels["111"] = new DiscordChannel("111", DiscordChannelType.GuildCategory, "100", "Team");
        Discord.Channels["112"] = new DiscordChannel("112", DiscordChannelType.PublicThread, "100", "release", ParentId: "110");
        Discord.Channels["210"] = new DiscordChannel("210", GuildId: "200", Name: "private");
        Discord.Channels["310"] = new DiscordChannel("310", GuildId: "300", Name: "lobby");
        Discord.Channels["410"] = new DiscordChannel("410", GuildId: "400", Name: "lab");
        Discord.Channels["900"] = new DiscordChannel("900", DiscordChannelType.DirectMessage);

        var discord = new DiscordOptions();
        // No cache on the collector side, so a first use is visible to the next event at once.
        var assistant = new DiscordAssistantOptions { ApplicationId = "555", WatchCacheLifetime = TimeSpan.Zero };
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        services.AddDiscordAssistant(discord, assistant);
        services.AddDiscordAttentionCollector(discord, assistant);
        services.AddHttpClient<DiscordInteractionClient>().ConfigurePrimaryHttpMessageHandler(() => Interactions);
        services.AddSingleton<IDiscordRestClient>(Discord);
        services.AddSingleton<IDiscordUserClient>(People);
        _services = services.BuildServiceProvider();
    }

    public Task<DiscordMcpResponse> PostAsync(string? token, object message) =>
        _services.GetRequiredService<DiscordMcpProcessor>().ProcessAsync(
            token is null ? null : "Bearer " + token, JsonSerializer.Serialize(message), CancellationToken.None);

    /// <summary>Calls a tool and returns (is it an error, the text of its answer).</summary>
    public async Task<(bool IsError, string Text)> CallAsync(string token, string tool, object? arguments = null)
    {
        var response = await PostAsync(token, new
        {
            jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = tool, arguments = arguments ?? new { } },
        });
        using var document = JsonDocument.Parse(response.Body!);
        var result = document.RootElement.GetProperty("result");
        return (result.GetProperty("isError").GetBoolean(), result.GetProperty("content")[0].GetProperty("text").GetString()!);
    }

    /// <summary>Delivers a gateway event as the bot's connection would.</summary>
    public Task DispatchAsync(string type, object data) =>
        _services.GetRequiredService<IDiscordGatewayEventHandler>().OnDispatchAsync(
            new DiscordGatewayDispatch(type, JsonSerializer.SerializeToElement(data), 1), CancellationToken.None);

    public void Dispose() => _services.Dispose();
}
