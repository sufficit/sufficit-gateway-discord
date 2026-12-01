using System.Text.Json;

namespace Sufficit.Gateway.Discord.Assistant;

public sealed record DiscordTool(string Name, string Description, object InputSchema, bool ReadOnly,
    Func<DiscordCaller, JsonElement, CancellationToken, Task<object>> Handler);
