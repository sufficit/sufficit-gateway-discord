using System.Threading.Channels;
using Sufficit.Gateway.Discord.Gateway;

namespace Sufficit.Gateway.Discord.Tests;

internal sealed class RecordingEventHandler : IDiscordGatewayEventHandler
{
    private readonly Channel<DiscordGatewayDispatch> _events = Channel.CreateUnbounded<DiscordGatewayDispatch>();

    public bool FailNext { get; set; }

    public Task OnDispatchAsync(DiscordGatewayDispatch dispatch, CancellationToken ct)
    {
        _events.Writer.TryWrite(dispatch);
        if (!FailNext) return Task.CompletedTask;
        FailNext = false;
        throw new InvalidOperationException("handler failure");
    }

    public async Task<DiscordGatewayDispatch> NextAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        return await _events.Reader.ReadAsync(limit.Token);
    }
}
