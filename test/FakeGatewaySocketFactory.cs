using System.Threading.Channels;
using Sufficit.Gateway.Discord.Gateway;

namespace Sufficit.Gateway.Discord.Tests;

internal sealed class FakeGatewaySocketFactory : IDiscordGatewaySocketFactory
{
    private readonly Channel<FakeGatewaySocket> _connections = Channel.CreateUnbounded<FakeGatewaySocket>();

    public Task<IDiscordGatewaySocket> ConnectAsync(Uri address, CancellationToken ct)
    {
        var socket = new FakeGatewaySocket { Address = address };
        _connections.Writer.TryWrite(socket);
        return Task.FromResult<IDiscordGatewaySocket>(socket);
    }

    public async Task<FakeGatewaySocket> NextConnectionAsync()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        return await _connections.Reader.ReadAsync(limit.Token);
    }
}
