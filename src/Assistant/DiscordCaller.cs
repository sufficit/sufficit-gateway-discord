namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>The person behind a request, as Discord itself identified them.</summary>
/// <param name="ManagedServers">Servers this person runs (owner, administrator or manager): id to name.</param>
public sealed record DiscordCaller(string UserId, string DisplayName, IReadOnlyDictionary<string, string> ManagedServers);
