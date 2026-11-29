namespace PruebaTecnicaBackend.Dominio.Modelo;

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
