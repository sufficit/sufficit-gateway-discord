using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

/// <summary>
/// Compact streamable-HTTP MCP, independent of the web framework: one JSON-RPC message in, one
/// answer out. The bearer is the person's Discord access token; it is the only credential and is
/// checked with Discord on every request (briefly cached). No session state is kept.
/// </summary>
public sealed class DiscordMcpProcessor(DiscordTools tools, IDiscordCallerResolver callers,
    ILogger<DiscordMcpProcessor> logger)
{
    private const string ProtocolVersion = "2025-06-18";
    private static readonly string[] SupportedVersions = ["2025-06-18", "2025-03-26", "2024-11-05"];

    /// <param name="authorization">The request's <c>Authorization</c> header, as received.</param>
    /// <param name="body">The request body.</param>
    public async Task<DiscordMcpResponse> ProcessAsync(string? authorization, string body, CancellationToken ct)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["MCP-Protocol-Version"] = ProtocolVersion };
        DiscordCaller? caller = null;
        if (AuthenticationHeaderValue.TryParse(authorization, out var header)
            && string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(header.Parameter))
        {
            try
            {
                caller = await callers.ResolveAsync(header.Parameter, ct).ConfigureAwait(false);
            }
            catch (Exception error) when (error is DiscordApiException or HttpRequestException)
            {
                logger.LogWarning("Discord could not confirm a caller ({Error}).", error.GetType().Name);
                return Error(headers, default, -32603, "Discord is unavailable; try again shortly.", 503);
            }
        }
        if (caller is null)
        {
            headers["WWW-Authenticate"] = "Bearer";
            return Error(headers, default, -32001, "Connect your Discord account to use this integration.", 401);
        }

        JsonElement message;
        try
        {
            using var document = JsonDocument.Parse(body);
            message = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return Error(headers, default, -32700, "Parse error.", 400);
        }
        var id = message.ValueKind == JsonValueKind.Object && message.TryGetProperty("id", out var given) ? given : default;
        if (message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("method", out var name)
            || name.ValueKind != JsonValueKind.String)
            return Error(headers, id, -32600, "Invalid Request: method is required.", 400);
        var parameters = message.TryGetProperty("params", out var given2) ? given2 : default;

        switch (name.GetString())
        {
            case "initialize":
                headers["mcp-session-id"] = Guid.NewGuid().ToString("N");
                var asked = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("protocolVersion", out var version)
                    && version.ValueKind == JsonValueKind.String ? version.GetString() : null;
                return Result(headers, id, new
                {
                    protocolVersion = SupportedVersions.Contains(asked) ? asked : ProtocolVersion,
                    capabilities = new { tools = new { listChanged = false } },
                    serverInfo = new { name = "Discord MCP Server", version = typeof(DiscordMcpProcessor).Assembly.GetName().Version?.ToString() ?? "0" },
                });
            case "ping":
                return Result(headers, id, new { });
            case "tools/list":
                return Result(headers, id, new
                {
                    tools = tools.Tools.Select(tool => new
                    {
                        name = tool.Name,
                        description = tool.Description,
                        inputSchema = tool.InputSchema,
                        annotations = new { readOnlyHint = tool.ReadOnly, openWorldHint = true },
                    }),
                });
            case "tools/call":
                return await CallAsync(headers, id, parameters, caller, ct).ConfigureAwait(false);
            case var notification when notification!.StartsWith("notifications/", StringComparison.Ordinal):
                return new DiscordMcpResponse(202, null, headers);
            default:
                return Error(headers, id, -32601, "Method not found.", 200);
        }
    }

    private async Task<DiscordMcpResponse> CallAsync(Dictionary<string, string> headers, JsonElement id,
        JsonElement parameters, DiscordCaller caller, CancellationToken ct)
    {
        var name = parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty("name", out var given)
            && given.ValueKind == JsonValueKind.String ? given.GetString() : null;
        var tool = tools.Tools.FirstOrDefault(candidate => candidate.Name == name);
        if (tool is null) return Error(headers, id, -32602, "Unknown tool.", 200);
        var arguments = parameters.TryGetProperty("arguments", out var given2) ? given2 : default;
        try
        {
            var answer = await tool.Handler(caller, arguments, ct).ConfigureAwait(false);
            return ToolResult(headers, id, JsonSerializer.Serialize(answer, JsonSerializerOptions.Web), false);
        }
        catch (DiscordToolException error)
        {
            return ToolResult(headers, id, error.Message, true);
        }
        catch (DiscordApiException error)
        {
            return ToolResult(headers, id, error.IsAccessDenied
                ? "The assistant cannot see or write there. Check its permissions in that channel."
                : error.Message, true);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError("Tool {Tool} failed ({Error}).", tool.Name, error.GetType().Name);
            return ToolResult(headers, id, "The request failed. Try again shortly.", true);
        }
    }

    private static DiscordMcpResponse ToolResult(Dictionary<string, string> headers, JsonElement id, string text, bool isError) =>
        Result(headers, id, new { content = new[] { new { type = "text", text } }, isError });

    private static DiscordMcpResponse Result(Dictionary<string, string> headers, JsonElement id, object result) =>
        new(200, JsonSerializer.Serialize(new { jsonrpc = "2.0", id = IdOrNull(id), result }, JsonSerializerOptions.Web), headers);

    private static DiscordMcpResponse Error(Dictionary<string, string> headers, JsonElement id, int code, string message, int status) =>
        new(status, JsonSerializer.Serialize(new { jsonrpc = "2.0", id = IdOrNull(id), error = new { code, message } }, JsonSerializerOptions.Web), headers);

    private static object? IdOrNull(JsonElement id) => id.ValueKind is JsonValueKind.String or JsonValueKind.Number ? id : null;
}
