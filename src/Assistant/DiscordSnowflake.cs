using System.Globalization;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>Discord ids are unsigned 64-bit numbers sent as text; the database stores the number.</summary>
internal static class DiscordSnowflake
{
    public static ulong Parse(string id) =>
        ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ArgumentException("A Discord id must be a number.", nameof(id));

    public static string Text(object value) => Convert.ToUInt64(value, CultureInfo.InvariantCulture)
        .ToString(CultureInfo.InvariantCulture);
}
