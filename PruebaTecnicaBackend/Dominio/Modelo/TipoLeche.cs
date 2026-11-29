namespace PruebaTecnicaBackend.Dominio.Modelo;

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
