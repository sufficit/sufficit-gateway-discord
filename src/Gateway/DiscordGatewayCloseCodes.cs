namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>How the client reacts to the close codes Discord documents.</summary>
public static class DiscordGatewayCloseCodes
{
    /// <summary>Reconnecting cannot help: authentication failed, bad shard/version, or intents refused.</summary>
    public static bool IsFatal(int? code) => code is 4004 or 4010 or 4011 or 4012 or 4013 or 4014;

    /// <summary>The session is gone: the next connection identifies again instead of resuming.</summary>
    public static bool EndsSession(int? code) => code is 1000 or 1001 or 4007 or 4009;

    public static string Describe(int code) => code switch
    {
        4004 => "Discord rejected the bot token.",
        4013 => "Discord rejected the requested intents as invalid.",
        4014 => "The application is not allowed one of the requested intents; enable it in its settings.",
        _ => $"Discord closed the gateway with code {code}, which cannot be retried.",
    };
}
