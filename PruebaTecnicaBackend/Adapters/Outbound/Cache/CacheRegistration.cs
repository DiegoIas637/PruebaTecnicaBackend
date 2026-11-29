using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adapters.Outbound.Persistence;
using PruebaTecnicaBackend.Application.Ports.Outbound;

namespace PruebaTecnicaBackend.Adapters.Outbound.Cache;

public static class CacheRegistration
{
    public static IServiceCollection AddInMemoryCache(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CacheOptions>(configuration.GetSection(CacheOptions.Section));
        services.AddMemoryCache();
        services.AddOptions<MemoryCacheOptions>()
            .Configure<IOptions<CacheOptions>>((memory, cache) => memory.SizeLimit = cache.Value.MaxEntries);
        services.AddSingleton<TripCacheInvalidator>();

        services.Replace(ServiceDescriptor.Scoped<ITripRepository>(sp =>
        {
            var persistence = sp.GetRequiredService<EfTripRepository>();
            var options = sp.GetRequiredService<IOptions<CacheOptions>>();
            if (!options.Value.Enabled)
                return persistence;
            return new CachedTripRepository(
                persistence,
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<TripCacheInvalidator>(),
                options);
        }));
        return services;
    }
}
