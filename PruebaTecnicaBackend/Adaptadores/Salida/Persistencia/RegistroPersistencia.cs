using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adaptadores.Salida.Catalogo;
using PruebaTecnicaBackend.Aplicacion.Puertos.Salida;

namespace PruebaTecnicaBackend.Adaptadores.Salida.Persistencia;

public static class RegistroPersistencia
{
    private const string CadenaPorDefecto = "Data Source=App_Data/recoleccion.db;Default Timeout=30";

    public static IServiceCollection AgregarPersistenciaSqlite(this IServiceCollection services, IConfiguration configuracion)
    {
        services.Configure<DatosOptions>(configuracion.GetSection(DatosOptions.Seccion));
        services.AddDbContext<AppDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IConfiguration>().GetConnectionString("Principal") ?? CadenaPorDefecto));
        services.AddSingleton<CompuertaEscritura>();
        services.AddScoped<RepositorioViajesEf>();
        services.AddScoped<IRepositorioViajes>(sp => sp.GetRequiredService<RepositorioViajesEf>());
        return services;
    }

    public static async Task PrepararBaseDeDatosAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        var cadena = new SqliteConnectionStringBuilder(db.Database.GetConnectionString());
        var directorio = Path.GetDirectoryName(Path.GetFullPath(cadena.DataSource));
        if (!string.IsNullOrEmpty(directorio))
            Directory.CreateDirectory(directorio);

        await InicializadorBd.InicializarAsync(
            db,
            sp.GetRequiredService<CatalogoJson>(),
            sp.GetRequiredService<IOptions<DatosOptions>>().Value,
            sp.GetRequiredService<TimeProvider>());
    }
}
