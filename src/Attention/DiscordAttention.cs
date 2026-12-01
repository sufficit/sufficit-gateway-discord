using Sufficit.Gateway.Discord.Models;

namespace Sufficit.Gateway.Discord.Attention;

/// <param name="UserId">The watched person concerned; for a direct message, its author.</param>
public sealed record DiscordAttention(DiscordAttentionKind Kind, string UserId, DiscordMessage Message);
