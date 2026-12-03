using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sufficit.Gateway.Discord.Gateway;

namespace Sufficit.Gateway.Discord.Assistant;

public static class AssistantServiceCollectionExtensions
{
    /// <summary>
    /// The API side: the tools and the MCP processor. The host maps one route to
    /// <see cref="DiscordMcpProcessor"/>. Stores are MySQL when a connection string is configured,
    /// otherwise in memory (tests and single-process development).
    /// </summary>
    public static IServiceCollection AddDiscordAssistant(this IServiceCollection services, DiscordOptions discord,
        DiscordAssistantOptions assistant)
    {
        AddShared(services, discord, assistant);
        services.TryAddSingleton<BotServerDirectory>();
        services.TryAddSingleton<ServerAccess>();
        services.TryAddSingleton<IDiscordCallerResolver, DiscordCallerResolver>();
        services.TryAddSingleton<DiscordTools>();
        services.TryAddSingleton<DiscordMcpProcessor>();
        return services;
    }

    /// <summary>
    /// The collecting side: the gateway handler that fills the pending inbox. The host runs
    /// <see cref="DiscordGatewayClient"/>; exactly one process may do so per bot.
    /// </summary>
    public static IServiceCollection AddDiscordAttentionCollector(this IServiceCollection services, DiscordOptions discord,
        DiscordAssistantOptions assistant)
    {
        AddShared(services, discord, assistant);
        services.AddHttpClient<Sufficit.Gateway.Discord.Rest.DiscordInteractionClient>().RemoveAllLoggers();
        services.TryAddSingleton<DiscordPrivateCollector>();
        services.TryAddSingleton<IDiscordGatewayEventHandler>(provider => new DiscordAttentionCollector(
            new CachingDiscordWatchStore(provider.GetRequiredService<IDiscordWatchStore>(), assistant,
                provider.GetRequiredService<TimeProvider>()),
            provider.GetRequiredService<IDiscordAttentionStore>(), assistant,
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DiscordAttentionCollector>>(),
            provider.GetRequiredService<DiscordPrivateCollector>().HandleAsync));
        return services;
    }

    private static void AddShared(IServiceCollection services, DiscordOptions discord, DiscordAssistantOptions assistant)
    {
        ArgumentNullException.ThrowIfNull(discord);
        ArgumentNullException.ThrowIfNull(assistant);
        services.AddDiscordGateway(discord);
        services.TryAddSingleton(assistant);
        if (string.IsNullOrWhiteSpace(assistant.ConnectionString))
        {
            services.TryAddSingleton<IDiscordDmRoutes, InMemoryDiscordDmRoutes>();
            services.TryAddSingleton<IDiscordWatchStore, InMemoryDiscordWatchStore>();
            services.TryAddSingleton<IDiscordAttentionStore, InMemoryDiscordAttentionStore>();
        }
        else
        {
            services.TryAddSingleton<IDiscordDmRoutes, MySqlDiscordDmRoutes>();
            services.TryAddSingleton<IDiscordWatchStore, MySqlDiscordWatchStore>();
            services.TryAddSingleton<IDiscordAttentionStore, MySqlDiscordAttentionStore>();
        }
    }
}
