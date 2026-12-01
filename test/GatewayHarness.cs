using Sufficit.Gateway.Discord.Gateway;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>A running gateway client with its scripted sockets and recorded events.</summary>
internal sealed record GatewayHarness(DiscordGatewayClient Client, FakeGatewaySocketFactory Sockets,
    RecordingEventHandler Events, CancellationTokenSource Stop, Task Run);
