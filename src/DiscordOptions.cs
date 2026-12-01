namespace Sufficit.Gateway.Discord;

/// <summary>Settings of one bot application. The token is a secret: never log it.</summary>
public sealed class DiscordOptions
{
    /// <summary>Bot token of the application (without the <c>Bot</c> prefix).</summary>
    public string BotToken { get; set; } = string.Empty;

    /// <summary>REST base address, including the API version.</summary>
    public string ApiBaseUrl { get; set; } = "https://discord.com/api/v10";

    /// <summary>First gateway address; a resume uses the address Discord returned in READY.</summary>
    public string GatewayUrl { get; set; } = "wss://gateway.discord.gg";

    /// <summary>Events the gateway connection subscribes to.</summary>
    public DiscordIntents Intents { get; set; } = DiscordIntents.Guilds | DiscordIntents.GuildMessages
        | DiscordIntents.DirectMessages | DiscordIntents.MessageContent;

    /// <summary>How many times a rate-limited REST call is retried before failing.</summary>
    public int MaxRateLimitRetries { get; set; } = 3;

    /// <summary>Longest wait accepted from a rate-limit answer; a longer one fails the call.</summary>
    public TimeSpan MaxRateLimitDelay { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Longest pause between two gateway connection attempts.</summary>
    public TimeSpan MaxReconnectDelay { get; set; } = TimeSpan.FromMinutes(2);

    public bool Configured => !string.IsNullOrWhiteSpace(BotToken);
}
