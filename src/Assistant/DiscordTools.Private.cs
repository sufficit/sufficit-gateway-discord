using System.Text.Json;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

public sealed partial class DiscordTools
{
    private async Task<object> EnableDmAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        if (!await routes.EnableAsync(caller.UserId, ct))
            throw new DiscordToolException("Envie genius desvincular ao bot para encerrar o vínculo anterior.");
        return new
        {
            enabled = true,
            installUrl = string.IsNullOrEmpty(options.ApplicationId) ? null :
                $"https://discord.com/oauth2/authorize?client_id={Uri.EscapeDataString(options.ApplicationId)}&integration_type=1&scope=applications.commands",
            command = DiscordPrivateCollector.Command
        };
    }

    private async Task<object> InviteDmAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        if (await routes.OwnerAsync(caller.UserId, ct) != caller.UserId)
            throw new DiscordToolException("Ative as mensagens privadas primeiro.");
        return new { sendToBot = DiscordPrivateCollector.ClaimPrefix + await routes.InviteAsync(caller.UserId, ct), expiresInMinutes = 60 };
    }

    private async Task<object> ReplyDmAsync(DiscordCaller caller, JsonElement arguments, CancellationToken ct)
    {
        var id = DiscordToolArguments.RequiredId(arguments, "messageId");
        var text = DiscordToolArguments.Required(arguments, "text");
        if (text.Length > DiscordRestClient.MaxMessageLength) throw new DiscordToolException("Mensagem muito longa.");
        var item = (await inbox.PendingAsync(caller.UserId, ct)).FirstOrDefault(i => i.Id == id && i.Kind == "bot_dm");
        if (item is null || await routes.OwnerAsync(item.AuthorId, ct) != caller.UserId)
            throw new DiscordToolException("Mensagem privada indisponível para resposta.");
        var sent = await rest.SendMessageAsync(item.ChannelId, text, item.Id, ct);
        return new { messageId = sent.Id, channelId = item.ChannelId };
    }
}
