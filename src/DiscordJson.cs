using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sufficit.Gateway.Discord;

/// <summary>The one serializer configuration for Discord payloads (snake_case, unknown fields ignored).</summary>
public static class DiscordJson
{
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
