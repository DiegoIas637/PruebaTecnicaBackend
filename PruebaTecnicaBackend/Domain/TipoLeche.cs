namespace PruebaTecnicaBackend.Domain;

/// <summary>
/// Parámetros propios de cada tipo de leche. Agregar un tipo (p. ej. cabra) es agregar una entrada en
/// Datos/catalogo.json, sin tocar el código de las reglas.
/// </summary>
public sealed record TipoLeche(
    string Codigo,
    int DensidadGramosPorLitro,
    int PrecioCopPorLitro,
    int BonificacionFrioCopPorLitro,
    decimal TemperaturaBonificacionMaximaC,
    decimal TemperaturaMaximaAceptableC)
{
    public long ValorCop(int litros, decimal temperaturaC)
    {
        var porLitro = PrecioCopPorLitro + (temperaturaC <= TemperaturaBonificacionMaximaC ? BonificacionFrioCopPorLitro : 0);
        return (long)litros * porLitro;
    }

    public long Gramos(int litros) => (long)litros * DensidadGramosPorLitro;
}
