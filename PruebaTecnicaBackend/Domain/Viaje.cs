namespace PruebaTecnicaBackend.Domain;

/// <summary>
/// Recorrido de un carrotanque por su ruta en una madrugada. Guarda los acumulados de carga para que
/// la verificación "cabe" sea una sola actualización condicional atómica (sin sumar el historial).
/// Capacidad y carga útil se copian del carrotanque al crear el viaje: un cambio posterior en el catálogo no altera viajes en curso.
/// </summary>
public sealed class Viaje
{
    public required string Id { get; init; }
    public required string Ruta { get; init; }
    public required string Placa { get; init; }
    public required string TipoLeche { get; init; }
    public required int CapacidadLitros { get; init; }
    public required long CargaUtilGramos { get; init; }
    public long LitrosAcumulados { get; init; }
    public long GramosAcumulados { get; init; }

    public CargaViaje Carga(int densidadGramosPorLitro) =>
        new(LitrosAcumulados, GramosAcumulados, CapacidadLitros, CargaUtilGramos, densidadGramosPorLitro);
}
