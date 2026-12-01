using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Sufficit.Gateway.Discord.Gateway;

/// <summary>
/// One gateway connection of the bot (single shard): identify, heartbeat, resume after a drop, and
/// delivery of every event to the handler. <see cref="RunAsync"/> returns only when cancelled and
/// throws <see cref="DiscordGatewayFatalException"/> when reconnecting cannot help.
/// </summary>
public sealed class DiscordGatewayClient(DiscordOptions options, IDiscordGatewaySocketFactory sockets,
    IDiscordGatewayEventHandler handler, ILogger<DiscordGatewayClient> logger, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim _send = new(1, 1);

    public DiscordGatewaySession Session { get; } = new();

    /// <summary>True between a READY/RESUMED and the end of that connection.</summary>
    public bool Connected { get; private set; }

    public async Task RunAsync(CancellationToken ct)
    {
        if (!options.Configured) throw new InvalidOperationException("The Discord bot token is not configured.");
        var failures = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var worked = await RunConnectionAsync(ct).ConfigureAwait(false);
                failures = worked ? 0 : failures + 1;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (DiscordGatewayFatalException)
            {
                throw;
            }
            catch (Exception error)
            {
                failures++;
                logger.LogWarning("Discord gateway connection failed ({Error}); attempt {Attempt}.",
                    error.GetType().Name, failures);
            }
            finally
            {
                Connected = false;
            }
            try
            {
                await Task.Delay(ReconnectDelay(failures), _clock, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>1 s after a clean drop, then doubling per consecutive failure up to the configured bound.</summary>
    internal TimeSpan ReconnectDelay(int failures)
    {
        var seconds = Math.Pow(2, Math.Clamp(failures, 0, 16));
        return TimeSpan.FromSeconds(Math.Min(seconds, Math.Max(1, options.MaxReconnectDelay.TotalSeconds)));
    }

    /// <summary>Runs one connection until it ends; true when it got as far as a live session.</summary>
    private async Task<bool> RunConnectionAsync(CancellationToken ct)
    {
        var address = new Uri(((Session.CanResume ? Session.ResumeUrl : null) ?? options.GatewayUrl).TrimEnd('/')
            + "/?v=10&encoding=json");
        await using var socket = await sockets.ConnectAsync(address, ct).ConfigureAwait(false);
        using var connection = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var acknowledged = new[] { true };
        Task? heartbeat = null;
        var live = false;
        try
        {
            while (true)
            {
                var frame = await socket.ReceiveAsync(connection.Token).ConfigureAwait(false);
                if (frame.Closed)
                {
                    if (DiscordGatewayCloseCodes.IsFatal(frame.CloseCode))
                        throw new DiscordGatewayFatalException(frame.CloseCode!.Value,
                            DiscordGatewayCloseCodes.Describe(frame.CloseCode.Value));
                    if (DiscordGatewayCloseCodes.EndsSession(frame.CloseCode)) Session.Reset();
                    return live;
                }
                using var document = JsonDocument.Parse(frame.Text!);
                var root = document.RootElement;
                var op = (DiscordGatewayOpCode)root.GetProperty("op").GetInt32();
                switch (op)
                {
                    case DiscordGatewayOpCode.Hello:
                        var interval = TimeSpan.FromMilliseconds(root.GetProperty("d").GetProperty("heartbeat_interval").GetDouble());
                        heartbeat = HeartbeatAsync(socket, interval, acknowledged, connection);
                        await SendAsync(socket, Session.CanResume ? ResumePayload() : IdentifyPayload(), connection.Token)
                            .ConfigureAwait(false);
                        break;
                    case DiscordGatewayOpCode.HeartbeatAck:
                        Volatile.Write(ref acknowledged[0], true);
                        break;
                    case DiscordGatewayOpCode.Heartbeat:
                        await SendAsync(socket, HeartbeatPayload(), connection.Token).ConfigureAwait(false);
                        break;
                    case DiscordGatewayOpCode.Reconnect:
                        return live;
                    case DiscordGatewayOpCode.InvalidSession:
                        if (root.GetProperty("d").ValueKind != JsonValueKind.True) Session.Reset();
                        return live;
                    case DiscordGatewayOpCode.Dispatch:
                        live = true;
                        await DispatchAsync(root, connection.Token).ConfigureAwait(false);
                        break;
                }
            }
        }
        finally
        {
            connection.Cancel();
            if (heartbeat is not null)
                try { await heartbeat.ConfigureAwait(false); } catch (OperationCanceledException) { }
            using var closing = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try { await socket.CloseAsync(closing.Token).ConfigureAwait(false); } catch (OperationCanceledException) { }
        }
    }

    private async Task DispatchAsync(JsonElement root, CancellationToken ct)
    {
        var type = root.GetProperty("t").GetString() ?? string.Empty;
        var sequence = root.GetProperty("s").GetInt64();
        var data = root.GetProperty("d").Clone();
        Session.Seen(sequence);
        if (type == DiscordGatewayDispatch.Ready)
        {
            Session.Started(data.GetProperty("session_id").GetString()!,
                data.TryGetProperty("resume_gateway_url", out var url) ? url.GetString() : null,
                data.TryGetProperty("user", out var user) && user.TryGetProperty("id", out var id) ? id.GetString() : null);
            Connected = true;
        }
        else if (type == "RESUMED")
        {
            Connected = true;
        }
        try
        {
            await handler.OnDispatchAsync(new DiscordGatewayDispatch(type, data, sequence), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            // The event body may hold message text: only its type and the failure type are logged.
            logger.LogError("Handling Discord event {Type} failed ({Error}).", type, error.GetType().Name);
        }
    }

    private async Task HeartbeatAsync(IDiscordGatewaySocket socket, TimeSpan interval, bool[] acknowledged,
        CancellationTokenSource connection)
    {
        var ct = connection.Token;
        // Discord asks for a random first beat so reconnecting bots do not synchronise.
        await Task.Delay(interval * Random.Shared.NextDouble(), _clock, ct).ConfigureAwait(false);
        while (true)
        {
            if (!Volatile.Read(ref acknowledged[0]))
            {
                // No acknowledgement since the last beat: the connection is dead; end it so the
                // outer loop resumes on a new one.
                connection.Cancel();
                return;
            }
            Volatile.Write(ref acknowledged[0], false);
            await SendAsync(socket, HeartbeatPayload(), ct).ConfigureAwait(false);
            await Task.Delay(interval, _clock, ct).ConfigureAwait(false);
        }
    }

    private async Task SendAsync(IDiscordGatewaySocket socket, string json, CancellationToken ct)
    {
        await _send.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await socket.SendAsync(json, ct).ConfigureAwait(false);
        }
        finally
        {
            _send.Release();
        }
    }

    private string HeartbeatPayload() =>
        JsonSerializer.Serialize(new { op = (int)DiscordGatewayOpCode.Heartbeat, d = Session.Sequence });

    private string IdentifyPayload() => JsonSerializer.Serialize(new
    {
        op = (int)DiscordGatewayOpCode.Identify,
        d = new
        {
            token = options.BotToken,
            intents = (int)options.Intents,
            properties = new { os = "linux", browser = "sufficit-gateway-discord", device = "sufficit-gateway-discord" },
        },
    });

    private string ResumePayload() => JsonSerializer.Serialize(new
    {
        op = (int)DiscordGatewayOpCode.Resume,
        d = new { token = options.BotToken, session_id = Session.SessionId, seq = Session.Sequence },
    });
}
