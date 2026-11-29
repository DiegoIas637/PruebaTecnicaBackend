using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adaptadores.Salida.Persistencia;
using PruebaTecnicaBackend.Aplicacion.Puertos.Salida;

namespace PruebaTecnicaBackend.Adaptadores.Salida.Cache;

public static class RegistroCache
{
    public static IServiceCollection AgregarCacheEnMemoria(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<CacheOptions>(configuracion.GetSection(CacheOptions.Seccion));
        services.AddMemoryCache();
        services.AddOptions<MemoryCacheOptions>()
            .Configure<IOptions<CacheOptions>>((memoria, cache) => memoria.SizeLimit = cache.Value.LimiteEntradas);
        services.AddSingleton<InvalidadorCacheViajes>();

        services.Replace(ServiceDescriptor.Scoped<IRepositorioViajes>(sp =>
        {
            var persistencia = sp.GetRequiredService<RepositorioViajesEf>();
            var opciones = sp.GetRequiredService<IOptions<CacheOptions>>();
            if (!opciones.Value.Habilitada)
                return persistencia;
            return new RepositorioViajesConCache(
                persistencia,
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<InvalidadorCacheViajes>(),
                opciones);
        }));
        return services;
    }
}
