using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sufficit.Gateway.Discord.Gateway;
using Sufficit.Gateway.Discord.Rest;

namespace Sufficit.Gateway.Discord;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the REST client and the gateway client for one bot. The host supplies the
    /// <see cref="IDiscordGatewayEventHandler"/> and decides when to run the gateway.
    /// </summary>
    public static IHttpClientBuilder AddDiscordGateway(this IServiceCollection services, DiscordOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        services.TryAddSingleton(options);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDiscordGatewaySocketFactory, WebSocketDiscordGatewaySocketFactory>();
        services.TryAddSingleton<DiscordGatewayClient>();
        // Called once per side (API, collector) that a host adds; the second call must not
        // register a second typed client.
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IDiscordRestClient)))
            return services.AddHttpClient(nameof(IDiscordRestClient));
        services.AddHttpClient<IDiscordUserClient, DiscordUserClient>();
        return services.AddHttpClient<IDiscordRestClient, DiscordRestClient>();
    }
}
