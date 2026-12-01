using System.Text.Json;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Reads tool arguments, turning a wrong shape into a readable tool error.</summary>
public static class DiscordToolArguments
{
    public static string? String(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()!.Trim()
            : null;

    public static string Required(JsonElement arguments, string name) =>
        String(arguments, name) ?? throw new DiscordToolException($"'{name}' is required.");

    /// <summary>A Discord id: digits only. Anything else is refused before reaching Discord.</summary>
    public static string RequiredId(JsonElement arguments, string name) => Id(Required(arguments, name), name);

    public static string? OptionalId(JsonElement arguments, string name) =>
        String(arguments, name) is { } value ? Id(value, name) : null;

    public static int Int(JsonElement arguments, string name, int fallback, int min, int max) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value)
        && value.TryGetInt32(out var number)
            ? Math.Clamp(number, min, max)
            : fallback;

    public static IReadOnlyCollection<string>? Ids(JsonElement arguments, string name)
    {
        if (arguments.ValueKind != JsonValueKind.Object || !arguments.TryGetProperty(name, out var value)
            || value.ValueKind != JsonValueKind.Array)
            return null;
        return value.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => Id(item.GetString()!, name)).ToHashSet(StringComparer.Ordinal);
    }

    private static string Id(string value, string name) =>
        value.Length <= 32 && value.All(char.IsAsciiDigit)
            ? value
            : throw new DiscordToolException($"'{name}' must be a Discord id (digits only).");
}
