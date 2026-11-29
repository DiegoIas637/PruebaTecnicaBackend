using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Adapters.Outbound.Catalog;
using PruebaTecnicaBackend.Application.Ports.Outbound;

namespace PruebaTecnicaBackend.Adapters.Outbound.Persistence;

public static class PersistenceRegistration
{
    private const string DefaultConnectionString = "Data Source=App_Data/collections.db;Default Timeout=30";

    public static IServiceCollection AddSqlitePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.Section));
        services.AddDbContext<AppDbContext>((sp, o) =>
            o.UseSqlite(sp.GetRequiredService<IConfiguration>().GetConnectionString("Main") ?? DefaultConnectionString));
        services.AddSingleton<WriteGate>();
        services.AddScoped<EfTripRepository>();
        services.AddScoped<ITripRepository>(sp => sp.GetRequiredService<EfTripRepository>());
        return services;
    }

    public static async Task PrepareDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        var connection = new SqliteConnectionStringBuilder(db.Database.GetConnectionString());
        var directory = Path.GetDirectoryName(Path.GetFullPath(connection.DataSource));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await DatabaseInitializer.InitializeAsync(
            db,
            sp.GetRequiredService<JsonCatalog>(),
            sp.GetRequiredService<IOptions<SeedOptions>>().Value,
            sp.GetRequiredService<TimeProvider>(),
            app.Environment.ContentRootPath);
    }
}
