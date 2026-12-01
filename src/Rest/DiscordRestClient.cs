using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Rest;

/// <summary>
/// <see cref="IDiscordRestClient"/> over <see cref="HttpClient"/>. A rate-limited call waits the
/// time Discord asks for and tries again, within the bounds of <see cref="DiscordOptions"/>.
/// </summary>
public sealed class DiscordRestClient(HttpClient http, DiscordOptions options, TimeProvider? clock = null)
    : IDiscordRestClient
{
    /// <summary>Discord's bound on a message's text.</summary>
    public const int MaxMessageLength = 2000;

    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    public async Task<DiscordUser> GetCurrentUserAsync(CancellationToken ct = default) =>
        await SendAsync<DiscordUser>(HttpMethod.Get, "users/@me", null, false, ct).ConfigureAwait(false)
        ?? throw Empty();

    public async Task<DiscordGatewayInfo> GetGatewayAsync(CancellationToken ct = default) =>
        await SendAsync<DiscordGatewayInfo>(HttpMethod.Get, "gateway/bot", null, false, ct).ConfigureAwait(false)
        ?? throw Empty();

    public async Task<IReadOnlyList<DiscordGuild>> GetGuildsAsync(string? after = null, CancellationToken ct = default) =>
        await SendAsync<List<DiscordGuild>>(HttpMethod.Get,
            "users/@me/guilds?limit=200" + (after is null ? "" : "&after=" + Segment(after)), null, false, ct)
            .ConfigureAwait(false) ?? [];

    public Task<DiscordGuild?> GetGuildAsync(string guildId, CancellationToken ct = default) =>
        SendAsync<DiscordGuild>(HttpMethod.Get, $"guilds/{Segment(guildId)}", null, true, ct);

    public Task<DiscordGuildMember?> GetGuildMemberAsync(string guildId, string userId, CancellationToken ct = default) =>
        SendAsync<DiscordGuildMember>(HttpMethod.Get, $"guilds/{Segment(guildId)}/members/{Segment(userId)}",
            null, true, ct);

    public async Task<IReadOnlyList<DiscordChannel>> GetGuildChannelsAsync(string guildId, CancellationToken ct = default) =>
        await SendAsync<List<DiscordChannel>>(HttpMethod.Get, $"guilds/{Segment(guildId)}/channels", null, false, ct)
            .ConfigureAwait(false) ?? [];

    public async Task<IReadOnlyList<DiscordChannel>> GetActiveThreadsAsync(string guildId, CancellationToken ct = default) =>
        (await SendAsync<DiscordThreadList>(HttpMethod.Get, $"guilds/{Segment(guildId)}/threads/active", null, false, ct)
            .ConfigureAwait(false))?.Threads ?? [];

    public Task<DiscordChannel?> GetChannelAsync(string channelId, CancellationToken ct = default) =>
        SendAsync<DiscordChannel>(HttpMethod.Get, $"channels/{Segment(channelId)}", null, true, ct);

    public async Task<IReadOnlyList<DiscordMessage>> GetMessagesAsync(string channelId,
        DiscordMessageQuery? query = null, CancellationToken ct = default)
    {
        query ??= new DiscordMessageQuery();
        var path = $"channels/{Segment(channelId)}/messages?limit={Math.Clamp(query.Limit, 1, 100)}";
        if (query.Before is not null) path += "&before=" + Segment(query.Before);
        else if (query.After is not null) path += "&after=" + Segment(query.After);
        else if (query.Around is not null) path += "&around=" + Segment(query.Around);
        return await SendAsync<List<DiscordMessage>>(HttpMethod.Get, path, null, false, ct).ConfigureAwait(false) ?? [];
    }

    public async Task<DiscordMessage> SendMessageAsync(string channelId, string content,
        string? replyToMessageId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(content)) throw new ArgumentException("Message text is required.", nameof(content));
        if (content.Length > MaxMessageLength)
            throw new ArgumentException($"Message text exceeds {MaxMessageLength} characters.", nameof(content));
        // Mentions are never parsed: text written by a model must not be able to ping a role or
        // everyone. An answer still notifies the author of the message it answers.
        var body = new Dictionary<string, object?>
        {
            ["content"] = content,
            ["allowed_mentions"] = new Dictionary<string, object?>
            {
                ["parse"] = Array.Empty<string>(),
                ["replied_user"] = replyToMessageId is not null,
            },
        };
        if (replyToMessageId is not null)
            body["message_reference"] = new Dictionary<string, object?>
            {
                ["message_id"] = replyToMessageId,
                ["fail_if_not_exists"] = false,
            };
        return await SendAsync<DiscordMessage>(HttpMethod.Post, $"channels/{Segment(channelId)}/messages", body, false, ct)
            .ConfigureAwait(false) ?? throw Empty();
    }

    public async Task<DiscordChannel> OpenDirectChannelAsync(string userId, CancellationToken ct = default) =>
        await SendAsync<DiscordChannel>(HttpMethod.Post, "users/@me/channels",
            new Dictionary<string, object?> { ["recipient_id"] = userId }, false, ct).ConfigureAwait(false)
        ?? throw Empty();

    private async Task<T?> SendAsync<T>(HttpMethod method, string path, object? body, bool missingIsNull,
        CancellationToken ct) where T : class
    {
        if (!options.Configured) throw new InvalidOperationException("The Discord bot token is not configured.");
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, options.ApiBaseUrl.TrimEnd('/') + "/" + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bot", options.BotToken);
            if (body is not null) request.Content = JsonContent.Create(body, options: DiscordJson.Options);
            using var response = await http.SendAsync(request, ct).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < options.MaxRateLimitRetries)
            {
                var wait = await RateLimitDelayAsync(response, ct).ConfigureAwait(false);
                if (wait <= options.MaxRateLimitDelay)
                {
                    await Task.Delay(wait, _clock, ct).ConfigureAwait(false);
                    continue;
                }
            }
            if (missingIsNull && response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
                return null;
            if (!response.IsSuccessStatusCode) throw await FailureAsync(response, ct).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NoContent) return null;
            return await response.Content.ReadFromJsonAsync<T>(DiscordJson.Options, ct).ConfigureAwait(false);
        }
    }

    private static async Task<TimeSpan> RateLimitDelayAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta) return delta;
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            if (document.RootElement.TryGetProperty("retry_after", out var seconds) && seconds.TryGetDouble(out var value))
                return TimeSpan.FromSeconds(Math.Max(0, value));
        }
        catch (JsonException) { }
        return TimeSpan.FromSeconds(1);
    }

    private static async Task<DiscordApiException> FailureAsync(HttpResponseMessage response, CancellationToken ct)
    {
        int? code = null;
        string? text = null;
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (document.RootElement.TryGetProperty("code", out var number) && number.TryGetInt32(out var value)) code = value;
                if (document.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    text = message.GetString();
            }
        }
        catch (JsonException) { }
        return new DiscordApiException(response.StatusCode, code,
            $"Discord refused the request (HTTP {(int)response.StatusCode}{(text is null ? "" : $": {text}")}).");
    }

    /// <summary>Ids are snowflakes (digits); anything else never reaches the path.</summary>
    private static string Segment(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > 32 || !id.All(char.IsAsciiDigit))
            throw new ArgumentException("A Discord id must be a number.", nameof(id));
        return id;
    }

    private static InvalidOperationException Empty() => new("Discord returned an empty answer.");
}
