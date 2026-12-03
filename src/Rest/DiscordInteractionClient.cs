using System.Net.Http.Headers;
using System.Net.Http.Json;
using Sufficit.Gateway.Discord.Assistant;

namespace Sufficit.Gateway.Discord.Rest;

internal sealed class DiscordInteractionClient(HttpClient http, DiscordOptions options)
{
    public async Task RegisterAsync(string applicationId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{options.ApiBaseUrl.TrimEnd('/')}/applications/{DiscordSnowflake.Parse(applicationId)}/commands");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bot", options.BotToken);
        request.Content = JsonContent.Create(new
        {
            type = 3, name = DiscordPrivateCollector.Command, integration_types = new[] { 1 }, contexts = new[] { 2 }
        });
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeferAsync(string id, string token, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(
            $"{options.ApiBaseUrl.TrimEnd('/')}/interactions/{DiscordSnowflake.Parse(id)}/{Uri.EscapeDataString(token)}/callback",
            new { type = 5, data = new { flags = 64 } }, ct);
        response.EnsureSuccessStatusCode();
    }
    public async Task CompleteAsync(string applicationId, string token, string message, CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync(
            $"{options.ApiBaseUrl.TrimEnd('/')}/webhooks/{DiscordSnowflake.Parse(applicationId)}/{Uri.EscapeDataString(token)}/messages/@original",
            new { content = message }, ct);
        response.EnsureSuccessStatusCode();
    }

}
