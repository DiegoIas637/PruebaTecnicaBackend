namespace PruebaTecnicaBackend.Domain;

/// <summary>
/// Hecho inmutable: una recolección no se modifica ni se elimina. Guarda solo la cédula enmascarada
/// del ganadero (nunca la completa) para que el historial no multiplique datos personales.
/// </summary>
public sealed class Recoleccion
{
    public required Guid Id { get; init; }
    public required string ViajeId { get; init; }
    public required string Tanque { get; init; }
    public required string Finca { get; init; }
    public required string CedulaEnmascarada { get; init; }
    public required EstadoRecoleccion Estado { get; init; }
    public MotivoNoRecoleccion? Motivo { get; init; }
    public required decimal AlturaCm { get; init; }
    public required decimal TemperaturaC { get; init; }
    public required Antibiotico Antibiotico { get; init; }
    public required int Litros { get; init; }
    public required long Gramos { get; init; }
    public required long ValorCop { get; init; }
    public required DateTimeOffset MedicionFin { get; init; }
    public required DateTimeOffset RegistradaEn { get; init; }
    public required DateTimeOffset RecibidaEn { get; init; }
}
