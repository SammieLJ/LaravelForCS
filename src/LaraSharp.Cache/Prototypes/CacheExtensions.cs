using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace LaraSharp.Cache.Prototypes;

/// <summary>Registers the prototype cache.</summary>
public static class CacheExtensions
{
    /// <summary>
    /// Adds <c>HybridCache</c> (memory; add a distributed cache registration to the application to share entries
    /// between instances) and <see cref="IAppCache"/>, with settings from the <c>Cache</c> section.
    /// </summary>
    public static IServiceCollection AddLaraSharpCache(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHybridCache();
        services.AddOptions<AppCacheOptions>()
            .Bind(configuration.GetSection(AppCacheOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<AppCacheOptions>, AppCacheOptionsValidator>());
        services.TryAddSingleton<IAppCache, HybridAppCache>();

        return services;
    }
}
