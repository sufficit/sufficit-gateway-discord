using System.Text.Json;

namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>One event from Discord, for example <c>MESSAGE_CREATE</c>.</summary>
/// <param name="Type">Event name as Discord sends it.</param>
/// <param name="Data">The event body; valid after the handler returns (it is a detached copy).</param>
public sealed record DiscordGatewayDispatch(string Type, JsonElement Data, long Sequence)
{
    public const string Ready = "READY";
    public const string MessageCreate = "MESSAGE_CREATE";
    public const string GuildCreate = "GUILD_CREATE";
    public const string GuildDelete = "GUILD_DELETE";

    public T? Read<T>() => Data.Deserialize<T>(DiscordJson.Options);
}
