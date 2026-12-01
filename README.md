# Sufficit.Gateway.Discord

A small .NET client for a Discord **bot** application: the REST calls a bot needs to read and
write in the servers it was added to, the gateway connection that delivers events, and two
helpers built on them.

It uses only Discord's documented bot API. It does not automate user accounts.

## What is in the package

| Area | Type | Purpose |
|---|---|---|
| REST | `IDiscordRestClient` / `DiscordRestClient` | Servers, channels, active threads, message history, sending, direct channels. Waits and retries on a rate limit, within configured bounds. |
| Gateway | `DiscordGatewayClient` | One connection (single shard): identify, heartbeat, resume after a drop, every event handed to an `IDiscordGatewayEventHandler`. |
| Person | `IDiscordUserClient` / `DiscordUserClient` | With a person's OAuth token (`identify guilds`): who they are and which servers they run. |
| Permissions | `DiscordPermissionCalculator` | Whether a member runs a server (owner, Administrator or Manage Server). |
| Attention | `DiscordAttentionClassifier` | Whether a new message is somebody wanting to talk to a watched person: a mention, a reply, or a direct message to the bot. |

## Use

```csharp
services.AddDiscordGateway(new DiscordOptions { BotToken = token });
services.AddSingleton<IDiscordGatewayEventHandler, MyHandler>();

// REST
var channels = await rest.GetGuildChannelsAsync(guildId);
var recent = await rest.GetMessagesAsync(channelId, new DiscordMessageQuery(Limit: 50));

// Events: returns when cancelled; throws DiscordGatewayFatalException when
// reconnecting cannot help (wrong token, intent not allowed).
await gateway.RunAsync(stoppingToken);
```

## Behaviour worth knowing

- **The token is a secret.** It is sent only in the `Authorization` header and the gateway
  identify payload, and never appears in an exception message or a log line.
- **Sent text cannot ping.** `SendMessageAsync` disables mention parsing, so text produced by
  a program cannot notify `@everyone` or a role. An answer still notifies the author of the
  message it answers.
- **Ids are checked.** Every id placed in a request path must be a number.
- **Message Content is a privileged intent.** It is on by default in `DiscordOptions.Intents`
  and must be enabled in the application's settings, or the gateway closes with code 4014,
  which surfaces as `DiscordGatewayFatalException`.
- **Event logging is content-free.** A failing handler is logged by event type and exception
  type only.
- **Single shard.** Enough for a bot in fewer than 2 500 servers.

## Build and test

```bash
dotnet test test
```

The suite uses a fake HTTP handler and a scripted gateway socket; it never calls Discord. It
also enforces the repository rules: one type per C# file and at most 400 lines per file.

Targets `net10.0`. Packages are published to NuGet from `main` by
[the workflow](.github/workflows/publish.yml) once the repository variable `NUGET_PUBLISH`
is `true`.
