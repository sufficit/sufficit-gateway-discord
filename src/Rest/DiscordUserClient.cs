using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Rest;

public sealed class DiscordUserClient(HttpClient http, DiscordOptions options) : IDiscordUserClient
{
    public async Task<DiscordUser?> GetUserAsync(string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAsync("users/@me", accessToken, ct).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized) return null;
        Ensure(response);
        return await response.Content.ReadFromJsonAsync<DiscordUser>(DiscordJson.Options, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct = default)
    {
        using var response = await SendAsync("users/@me/guilds?limit=200", accessToken, ct).ConfigureAwait(false);
        Ensure(response);
        return await response.Content.ReadFromJsonAsync<List<DiscordUserGuild>>(DiscordJson.Options, ct)
            .ConfigureAwait(false) ?? [];
    }

    private async Task<HttpResponseMessage> SendAsync(string path, string accessToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(accessToken)) throw new ArgumentException("An access token is required.", nameof(accessToken));
        using var request = new HttpRequestMessage(HttpMethod.Get, options.ApiBaseUrl.TrimEnd('/') + "/" + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await http.SendAsync(request, ct).ConfigureAwait(false);
    }

    private static void Ensure(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new DiscordApiException(response.StatusCode, null,
                $"Discord refused the request made for the person (HTTP {(int)response.StatusCode}).");
    }
}
