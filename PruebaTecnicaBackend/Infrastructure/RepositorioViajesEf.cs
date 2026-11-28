using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PruebaTecnicaBackend.Application;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Infrastructure;

/// <summary>
/// SQLite admite un solo escritor. Sin esta compuerta, 20 escrituras simultáneas compiten por el bloqueo del archivo
/// y los reintentos por SQLITE_BUSY producen colas de segundos. Con la compuerta esperan en orden (FIFO), sin reintentos.
/// Con un motor de servidor (PostgreSQL, SQL Server) la compuerta sobra: el UPDATE condicional bloquea solo la fila del viaje.
/// </summary>
public sealed class CompuertaEscritura
{
    public SemaphoreSlim Semaforo { get; } = new(1, 1);
}

public sealed class RepositorioViajesEf(AppDbContext db, ICatalogo catalogo, CompuertaEscritura compuerta) : IRepositorioViajes
{
    public Task<Viaje?> ObtenerViajeAsync(string viajeId, CancellationToken ct) =>
        db.Viajes.AsNoTracking().FirstOrDefaultAsync(v => v.Id == viajeId, ct);

    public Task<Recoleccion?> BuscarPorClaveAsync(string viajeId, string tanque, DateTimeOffset medicionFin, CancellationToken ct) =>
        db.Recolecciones.AsNoTracking()
            .FirstOrDefaultAsync(r => r.ViajeId == viajeId && r.Tanque == tanque && r.MedicionFin == medicionFin, ct);

    public async Task<ResultadoGuardado> GuardarAsync(Recoleccion r, CancellationToken ct)
    {
        await compuerta.Semaforo.WaitAsync(ct);
        try
        {
            return await GuardarEnTransaccionAsync(r, ct);
        }
        finally
        {
            compuerta.Semaforo.Release();
        }
    }

    private async Task<ResultadoGuardado> GuardarEnTransaccionAsync(Recoleccion r, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (r.Estado == EstadoRecoleccion.Recolectada)
        {
            // Verificar "cabe" y acumular es UNA sentencia: dos tablets o un reintento simultáneo no pueden
            // pasar ambos la validación con el mismo saldo (el defecto de la v1 era leer, sumar y escribir por separado).
            var litros = r.Litros;
            var gramos = r.Gramos;
            var filas = await db.Viajes
                .Where(v => v.Id == r.ViajeId
                            && v.LitrosAcumulados + litros <= v.CapacidadLitros
                            && v.GramosAcumulados + gramos <= v.CargaUtilGramos)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(v => v.LitrosAcumulados, v => v.LitrosAcumulados + litros)
                    .SetProperty(v => v.GramosAcumulados, v => v.GramosAcumulados + gramos), ct);

            if (filas == 0)
            {
                var viaje = await db.Viajes.AsNoTracking().FirstAsync(v => v.Id == r.ViajeId, ct);
                await tx.RollbackAsync(ct);
                var densidad = catalogo.ObtenerTipoLeche(viaje.TipoLeche).DensidadGramosPorLitro;
                return new ResultadoGuardado.NoCabe(viaje.Carga(densidad).RestanteLitros);
            }
        }

        db.Recolecciones.Add(r);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new ResultadoGuardado.Guardada(r);
        }
        catch (DbUpdateException ex) when (EsClaveDuplicada(ex))
        {
            // Carrera entre dos reintentos idénticos: el segundo pierde, se deshace su acumulado y se devuelve el ganador.
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var existente = await BuscarPorClaveAsync(r.ViajeId, r.Tanque, r.MedicionFin, ct)
                            ?? throw new InvalidOperationException("Clave duplicada sin fila existente.", ex);
            return new ResultadoGuardado.Repetida(existente);
        }
    }

    public async Task<PaginaRecolecciones> ListarAsync(string viajeId, EstadoRecoleccion? estado, int pagina, int tamano, CancellationToken ct)
    {
        var consulta = db.Recolecciones.AsNoTracking().Where(r => r.ViajeId == viajeId);
        if (estado is { } e)
            consulta = consulta.Where(r => r.Estado == e);

        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderByDescending(r => r.RegistradaEn).ThenByDescending(r => r.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .ToListAsync(ct);
        return new PaginaRecolecciones(items, total);
    }

    private static bool EsClaveDuplicada(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 };
}

