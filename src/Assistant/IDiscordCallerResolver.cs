namespace Sufficit.Gateway.Discord.Assistant;

public interface IDiscordCallerResolver
{
    /// <summary>Who owns this Discord access token; null when Discord rejects it.</summary>
    Task<DiscordCaller?> ResolveAsync(string accessToken, CancellationToken ct);
}
