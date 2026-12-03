using System.Text.Json;
using Sufficit.Gateway.Discord.Gateway;
using Sufficit.Gateway.Discord.Models;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord.Assistant;

internal sealed class DiscordPrivateCollector(IDiscordDmRoutes routes, IDiscordAttentionStore inbox,
    IDiscordRestClient bot, DiscordInteractionClient interactions, TimeProvider clock)
{
    internal const string Command = "Enviar ao meu agente";
    internal const string ClaimPrefix = "genius vincular ";
    internal const string Stop = "genius desvincular";

    public async Task HandleAsync(DiscordGatewayDispatch dispatch, CancellationToken ct)
    {
        if (dispatch.Type == DiscordGatewayDispatch.Ready &&
            dispatch.Data.TryGetProperty("application", out var app))
            await interactions.RegisterAsync(app.GetProperty("id").GetString()!, ct);
        else if (dispatch.Type == "INTERACTION_CREATE")
            await ShareAsync(dispatch.Data, ct);
        else if (dispatch.Type == DiscordGatewayDispatch.MessageCreate &&
            dispatch.Read<DiscordMessage>() is { GuildId: null, Author.Bot: false } message)
            await DirectAsync(message, ct);
    }

    private async Task DirectAsync(DiscordMessage message, CancellationToken ct)
    {
        var sender = message.Author!.Id;
        var content = message.Content?.Trim() ?? "";
        if (content.Equals(Stop, StringComparison.OrdinalIgnoreCase))
        {
            await routes.ReleaseAsync(sender, ct);
            await bot.SendMessageAsync(message.ChannelId, "Encaminhamento desativado.", ct: ct);
            return;
        }
        if (content.StartsWith(ClaimPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var code = content[ClaimPrefix.Length..].Trim().ToUpperInvariant();
            var claimed = code.Length == 32 && code.All(char.IsAsciiHexDigit) && await routes.ClaimAsync(sender, code, ct);
            await bot.SendMessageAsync(message.ChannelId, claimed
                ? "Vínculo ativo. As próximas mensagens serão encaminhadas. Para encerrar, envie genius desvincular."
                : "Convite inválido, expirado ou conta já vinculada.", ct: ct);
            return;
        }
        if (await routes.OwnerAsync(sender, ct) is { } owner)
            await SaveAsync(owner, "bot_dm", message, ct);
    }

    private async Task ShareAsync(JsonElement interaction, CancellationToken ct)
    {
        if (interaction.GetProperty("type").GetInt32() != 2 ||
            !interaction.TryGetProperty("context", out var context) || context.GetInt32() != 2 ||
            interaction.TryGetProperty("guild_id", out _) ||
            !interaction.TryGetProperty("data", out var data) || data.GetProperty("type").GetInt32() != 3 ||
            data.GetProperty("name").GetString() != Command) return;
        var owner = interaction.GetProperty("user").GetProperty("id").GetString()!;
        if (!interaction.GetProperty("authorizing_integration_owners").TryGetProperty("1", out var installer) ||
            installer.GetString() != owner) return;
        var token = interaction.GetProperty("token").GetString()!;
        var applicationId = interaction.GetProperty("application_id").GetString()!;
        await interactions.DeferAsync(interaction.GetProperty("id").GetString()!, token, ct);
        var target = data.GetProperty("target_id").GetString()!;
        var channel = interaction.GetProperty("channel_id").GetString();
        var result = "Ative as mensagens privadas com seu agente no Genius.";
        if (await routes.OwnerAsync(owner, ct) == owner &&
            data.GetProperty("resolved").GetProperty("messages").GetProperty(target).Deserialize<DiscordMessage>(DiscordJson.Options)
                is { GuildId: null, Author: not null } message && message.ChannelId == channel && message.Id == target)
        {
            await SaveAsync(owner, "personal_share", message, ct);
            result = "Mensagem disponível para o seu agente.";
        }
        await interactions.CompleteAsync(applicationId, token, result, ct);
    }

    private Task SaveAsync(string owner, string kind, DiscordMessage message, CancellationToken ct) =>
        inbox.AddAsync(owner, new DiscordPendingItem(message.Id, kind, "0", message.ChannelId,
            message.Author!.Id, message.Author.DisplayName, message.Content ?? "", clock.GetUtcNow()), ct);
}
