using PruebaTecnicaBackend.Aplicacion.CasosDeUso;
using PruebaTecnicaBackend.Aplicacion.Configuracion;
using PruebaTecnicaBackend.Aplicacion.Puertos.Entrada;

namespace PruebaTecnicaBackend.Aplicacion;

public static class RegistroAplicacion
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<ReglasOptions>(configuracion.GetSection(ReglasOptions.Seccion));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IRegistrarRecoleccion, RegistrarRecoleccion>();
        services.AddScoped<IConsultarRecolecciones, ConsultarRecolecciones>();
        return services;
    }
}
