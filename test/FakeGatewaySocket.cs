using System.Threading.Channels;
using Sufficit.Gateway.Discord.Gateway;

namespace Sufficit.Gateway.Discord.Tests;

/// <summary>A scripted connection: the test pushes frames and reads what the client sent.</summary>
internal sealed class FakeGatewaySocket : IDiscordGatewaySocket
{
    private readonly Channel<DiscordGatewayFrame> _incoming = Channel.CreateUnbounded<DiscordGatewayFrame>();
    private readonly Channel<string> _sent = Channel.CreateUnbounded<string>();

    public Uri? Address { get; set; }
    public bool ClosedByClient { get; private set; }

    public void Push(string json) => _incoming.Writer.TryWrite(new DiscordGatewayFrame(json));

    public void Close(int? code = null) => _incoming.Writer.TryWrite(new DiscordGatewayFrame(null, code));

    /// <summary>Next payload the client sent that is not a heartbeat.</summary>
    public async Task<string> NextSentAsync(TimeSpan? timeout = null)
    {
        using var limit = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(5));
        while (true)
        {
            var json = await _sent.Reader.ReadAsync(limit.Token);
            if (!json.Contains("\"op\":1,")) return json;
        }
    }

    public async Task<string> NextHeartbeatAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (true)
        {
            var json = await _sent.Reader.ReadAsync(limit.Token);
            if (json.Contains("\"op\":1,")) return json;
        }
    }

    public Task SendAsync(string json, CancellationToken ct)
    {
        _sent.Writer.TryWrite(json);
        return Task.CompletedTask;
    }

    public async Task<DiscordGatewayFrame> ReceiveAsync(CancellationToken ct) => await _incoming.Reader.ReadAsync(ct);

    public Task CloseAsync(CancellationToken ct)
    {
        ClosedByClient = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
