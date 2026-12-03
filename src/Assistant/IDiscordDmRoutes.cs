namespace Sufficit.Gateway.Discord.Assistant;

public interface IDiscordDmRoutes
{
    Task<string?> OwnerAsync(string sender, CancellationToken ct);
    Task<bool> EnableAsync(string owner, CancellationToken ct);
    Task<string> InviteAsync(string owner, CancellationToken ct);
    Task<bool> ClaimAsync(string sender, string code, CancellationToken ct);
    Task ReleaseAsync(string sender, CancellationToken ct);
}
