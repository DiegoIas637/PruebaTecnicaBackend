using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Aplicacion.Puertos.Salida;

namespace PruebaTecnicaBackend.Adaptadores.Salida.Catalogo;

public sealed class CatalogoOptions
{
    public const string Seccion = "Datos";

    public string RutaCatalogo { get; set; } = "Datos/catalogo.json";
}

public static class RegistroCatalogo
{
    public static IServiceCollection AgregarCatalogoJson(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<CatalogoOptions>(configuracion.GetSection(CatalogoOptions.Seccion));
        services.AddSingleton(sp =>
        {
            var opciones = sp.GetRequiredService<IOptions<CatalogoOptions>>().Value;
            var raiz = sp.GetRequiredService<IWebHostEnvironment>().ContentRootPath;
            return CatalogoJson.Cargar(Path.Combine(raiz, opciones.RutaCatalogo));
        });
        services.AddSingleton<ICatalogo>(sp => sp.GetRequiredService<CatalogoJson>());
        return services;
    }
}
