using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Application.Ports.Outbound;

namespace PruebaTecnicaBackend.Adapters.Outbound.Catalog;

public sealed class CatalogOptions
{
    public const string Section = "Catalog";

    public string FilePath { get; set; } = "Data/catalog.json";
}

public static class CatalogRegistration
{
    public static IServiceCollection AddJsonCatalog(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CatalogOptions>(configuration.GetSection(CatalogOptions.Section));
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<CatalogOptions>>().Value;
            var root = sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            return JsonCatalog.Load(Path.Combine(root, options.FilePath));
        });
        services.AddSingleton<ICatalog>(sp => sp.GetRequiredService<JsonCatalog>());
        return services;
    }
}
