namespace Sufficit.Gateway.Discord.Attention;

/// <summary>Why a message asks for somebody's attention.</summary>
public enum DiscordAttentionKind
{
    /// <summary>The person was mentioned by name.</summary>
    Mention,
    /// <summary>The message answers one the person wrote.</summary>
    Reply,
    /// <summary>The message was written directly to the bot.</summary>
    DirectMessage,
}
