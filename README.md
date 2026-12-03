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

## Assistant layer

`Sufficit.Gateway.Discord.Assistant` turns the client into something an AI agent can use on
behalf of a person, and is what the hosts wire up:

| Part | Type | Runs in |
|---|---|---|
| Tools and MCP transport | `DiscordTools`, `DiscordMcpProcessor` | The API host: map one route to `ProcessAsync(authorization, body)`. Stateless; any number of instances. |
| Collector | `DiscordAttentionCollector` | The one process that runs `DiscordGatewayClient` for the bot. |
| Shared state | `IDiscordWatchStore`, `IDiscordAttentionStore` | MySQL/MariaDB tables `disc_watch` and `disc_pending`, plus private message routes and invitation digests ([schema](src/Schema)); in memory when no connection string is set. |

Rules the layer enforces:

- **The caller is whoever Discord says owns the bearer token** (a person's OAuth access token,
  scopes `identify guilds`). Nothing else is trusted; the token is cached only as a hash.
- **A person reaches a server only when they run it and the bot is in it**, and a channel only
  when it belongs to such a server. A refusal has one wording and never reveals what exists.
- **A mention counts only in a server the mentioned person runs**, and only after that person
  first used the tools.
- Direct messages require an explicit sender binding. See [Private messages](#private-messages).

```csharp
services.AddDiscordAssistant(discordOptions, assistantOptions);          // API host
services.AddDiscordAttentionCollector(discordOptions, assistantOptions); // collector host
```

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

The MySQL stores are tested against a real server only when `DISCORD_TEST_MYSQL` holds a
connection string to a disposable database (the tests apply the schema and empty the tables);
otherwise those tests are skipped.

Targets `net10.0`. Packages are published to NuGet from `main` by
[the workflow](.github/workflows/publish.yml) once the repository variable `NUGET_PUBLISH`
is `true`.

### Private messages

After connecting the chosen agent, call `discord_dm_enable`. The owner's messages to
the bot then appear in `discord_pending`. To invite someone else, call
`discord_dm_invite` and share its one-use instruction privately. The contact sends
that instruction to the bot and receives confirmation. The invitation expires after
one hour. A sender can stop forwarding with `genius desvincular`.
Use `discord_dm_reply` with a pending bot message ID after the user approves the reply.

For a personal conversation, open the installation URL returned by `discord_dm_enable`,
install the application on your Discord account, then choose **Apps → Enviar ao meu agente**
on the message. Only the selected message's text is shared. The agent can draft a
response for the user. Private messages are available when the agent checks its pending inbox.

Before rollout, apply both SQL scripts under `src/Schema` in filename order and grant
SELECT, INSERT and DELETE on the two DM tables to the application account. Enable
**User Install** with **applications.commands** in the Discord Developer Portal and
use Gateway interaction delivery. On READY the collector registers the global message
command for user installs in private channels. Configure the assistant ApplicationId
on the MCP host so it returns the install URL.
