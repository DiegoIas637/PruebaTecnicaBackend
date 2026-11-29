using Microsoft.AspNetCore.Authentication;

namespace PruebaTecnicaBackend.Adaptadores.Entrada.Http.Seguridad;

public static class RegistroSeguridad
{
    public static IServiceCollection AgregarSesionSimulada(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<SesionesOptions>(configuracion.GetSection(SesionesOptions.Seccion));
        services.AddAuthentication(SesionSimuladaHandler.Esquema)
            .AddScheme<AuthenticationSchemeOptions, SesionSimuladaHandler>(SesionSimuladaHandler.Esquema, null);
        services.AddAuthorization();
        return services;
    }
}
