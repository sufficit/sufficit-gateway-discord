namespace Sufficit.Gateway.Discord.Rest;

/// <summary>Window of a channel history read. At most one of the anchors is used, in this order.</summary>
/// <param name="Limit">1 to 100 (Discord's bound); out-of-range values are clamped.</param>
public sealed record DiscordMessageQuery(int Limit = 50, string? Before = null, string? After = null,
    string? Around = null);
