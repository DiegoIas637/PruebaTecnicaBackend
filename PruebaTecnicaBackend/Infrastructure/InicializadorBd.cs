using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Infrastructure;

public sealed class DatosOptions
{
    public const string Seccion = "Datos";

    public string RutaCatalogo { get; set; } = "Datos/catalogo.json";
    public string RutaDemo { get; set; } = "Datos/demo.json";

    /// <summary>Crea el viaje V-R07-1119 y sus 5 recolecciones previas si no existen.</summary>
    public bool SembrarDemo { get; set; }

    /// <summary>Solo para medir rendimiento: cantidad de recolecciones históricas a insertar (viajes cerrados de la ruta R03).</summary>
    public int HistorialRecolecciones { get; set; }

    /// <summary>Solo para medir rendimiento: viajes V-PERF-01..N en la ruta R07 con TUB-209 vacío.</summary>
    public int ViajesRendimiento { get; set; }
}

public static class InicializadorBd
{
    // EnsureCreated + SQL directo en lugar de migraciones: la prueba tiene un solo corte y una BD embebida.
    // Con un motor de servidor se usarían migraciones de EF versionadas en el repositorio.
    public static async Task InicializarAsync(AppDbContext db, CatalogoJson catalogo, DatosOptions opciones, TimeProvider reloj)
    {
        await db.Database.EnsureCreatedAsync();
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            // Defensa en profundidad: aunque alguien ejecute SQL directo, el historial no se reescribe.
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER IF NOT EXISTS trg_recolecciones_sin_update BEFORE UPDATE ON recolecciones " +
                "BEGIN SELECT RAISE(ABORT, 'Las recolecciones son inmutables'); END;");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER IF NOT EXISTS trg_recolecciones_sin_delete BEFORE DELETE ON recolecciones " +
                "BEGIN SELECT RAISE(ABORT, 'Las recolecciones son inmutables'); END;");
        }

        if (opciones.SembrarDemo) await SembrarDemoAsync(db, catalogo, opciones);
        if (opciones.ViajesRendimiento > 0) await SembrarViajesRendimientoAsync(db, catalogo, opciones.ViajesRendimiento);
        if (opciones.HistorialRecolecciones > 0) await SembrarHistorialAsync(db, catalogo, opciones.HistorialRecolecciones, reloj);
    }

    private static Viaje NuevoViaje(CatalogoJson catalogo, string id, string ruta, string placa, string leche)
    {
        var c = catalogo.ObtenerCarrotanque(placa);
        return new Viaje
        {
            Id = id, Ruta = ruta, Placa = placa, TipoLeche = leche,
            CapacidadLitros = c.CapacidadLitros, CargaUtilGramos = c.CargaUtilGramos,
        };
    }

    private static async Task SembrarDemoAsync(AppDbContext db, CatalogoJson catalogo, DatosOptions opciones)
    {
        using var stream = File.OpenRead(opciones.RutaDemo);
        var demo = JsonSerializer.Deserialize<DemoDto>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        foreach (var v in demo.Viajes)
        {
            if (await db.Viajes.AnyAsync(x => x.Id == v.Id)) continue;

            var leche = catalogo.ObtenerTipoLeche(v.TipoLeche);
            var recolecciones = new List<Recoleccion>();
            foreach (var r in v.Recolecciones)
            {
                var tanque = catalogo.BuscarTanque(v.Ruta, r.Tanque)
                             ?? throw new InvalidOperationException($"Tanque {r.Tanque} no está en el catálogo.");
                recolecciones.Add(new Recoleccion
                {
                    Id = Guid.CreateVersion7(r.RegistradaEn), ViajeId = v.Id, Tanque = tanque.Codigo, Finca = tanque.Finca,
                    CedulaEnmascarada = tanque.CedulaEnmascarada, Estado = EstadoRecoleccion.Recolectada,
                    AlturaCm = r.AlturaCm, TemperaturaC = r.TemperaturaC, Antibiotico = Antibiotico.Negativo,
                    Litros = r.Litros, Gramos = leche.Gramos(r.Litros), ValorCop = leche.ValorCop(r.Litros, r.TemperaturaC),
                    MedicionFin = r.RegistradaEn.AddMinutes(-6), RegistradaEn = r.RegistradaEn, RecibidaEn = r.RegistradaEn,
                });
            }

            var carro = catalogo.ObtenerCarrotanque(v.Placa);
            db.Viajes.Add(new Viaje
            {
                Id = v.Id, Ruta = v.Ruta, Placa = v.Placa, TipoLeche = v.TipoLeche,
                CapacidadLitros = carro.CapacidadLitros, CargaUtilGramos = carro.CargaUtilGramos,
                LitrosAcumulados = recolecciones.Sum(x => (long)x.Litros),
                GramosAcumulados = recolecciones.Sum(x => x.Gramos),
            });
            db.Recolecciones.AddRange(recolecciones);
        }

        await db.SaveChangesAsync();
    }

    private static async Task SembrarViajesRendimientoAsync(AppDbContext db, CatalogoJson catalogo, int cantidad)
    {
        for (var i = 1; i <= cantidad; i++)
        {
            var id = $"V-PERF-{i:00}";
            if (!await db.Viajes.AnyAsync(v => v.Id == id))
                db.Viajes.Add(NuevoViaje(catalogo, id, "R07", "TUB-209", "VACA"));
        }
        await db.SaveChangesAsync();
    }

    private static async Task SembrarHistorialAsync(AppDbContext db, CatalogoJson catalogo, int total, TimeProvider reloj)
    {
        if (await db.Recolecciones.CountAsync() >= total) return;

        var tanque = catalogo.BuscarTanque("R03", "T-0901")!;
        var leche = catalogo.ObtenerTipoLeche("VACA");
        const int porViaje = 60;
        var inicio = reloj.GetUtcNow().AddDays(-400);
        var creadas = 0;
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        for (var v = 0; creadas < total; v++)
        {
            var viajeId = $"V-HIST-{v:0000}";
            if (!await db.Viajes.AnyAsync(x => x.Id == viajeId))
                db.Viajes.Add(NuevoViaje(catalogo, viajeId, "R03", "TUB-209", "VACA"));

            for (var i = 0; i < porViaje && creadas < total; i++, creadas++)
            {
                var fin = inicio.AddMinutes(v * 600 + i * 7);
                db.Recolecciones.Add(new Recoleccion
                {
                    Id = Guid.CreateVersion7(fin), ViajeId = viajeId, Tanque = tanque.Codigo, Finca = tanque.Finca,
                    CedulaEnmascarada = tanque.CedulaEnmascarada, Estado = EstadoRecoleccion.Recolectada,
                    AlturaCm = 45.0m, TemperaturaC = 4.2m, Antibiotico = Antibiotico.Negativo,
                    Litros = 601, Gramos = leche.Gramos(601), ValorCop = leche.ValorCop(601, 4.2m),
                    MedicionFin = fin, RegistradaEn = fin.AddMinutes(3), RecibidaEn = fin.AddMinutes(4),
                });
            }

            if (v % 80 == 79) { await db.SaveChangesAsync(); db.ChangeTracker.Clear(); }
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private sealed record DemoDto(List<ViajeDemo> Viajes);
    private sealed record ViajeDemo(string Id, string Ruta, string Placa, string TipoLeche, List<RecoleccionDemo> Recolecciones);
    private sealed record RecoleccionDemo(string Tanque, decimal AlturaCm, int Litros, decimal TemperaturaC, DateTimeOffset RegistradaEn);
}
