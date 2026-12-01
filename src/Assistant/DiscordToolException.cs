namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>A failure the caller may read (wrong argument, no access). Becomes a tool error, never a protocol error.</summary>
public sealed class DiscordToolException(string message) : Exception(message);
