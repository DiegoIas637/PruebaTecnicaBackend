using PruebaTecnicaBackend.Dominio.Modelo;

namespace PruebaTecnicaBackend.Dominio.Servicios;

public sealed record ResultadoEvaluacion(
    EstadoRecoleccion Estado,
    MotivoNoRecoleccion? Motivo,
    int Litros,
    long Gramos,
    long ValorCop)
{
    public static ResultadoEvaluacion NoRecolectada(MotivoNoRecoleccion motivo) =>
        new(EstadoRecoleccion.NoRecolectada, motivo, 0, 0, 0);
}

public static class PoliticaRecoleccion
{
    public static ResultadoEvaluacion Evaluar(
        TablaAforo aforo,
        TipoLeche leche,
        decimal alturaCm,
        decimal temperaturaC,
        Antibiotico antibiotico)
    {
        if (aforo.EstaPorDebajoDelAgitador(alturaCm))
            return ResultadoEvaluacion.NoRecolectada(MotivoNoRecoleccion.AlturaMinima);
        if (antibiotico == Antibiotico.Positivo)
            return ResultadoEvaluacion.NoRecolectada(MotivoNoRecoleccion.Antibiotico);
        if (temperaturaC > leche.TemperaturaMaximaAceptableC)
            return ResultadoEvaluacion.NoRecolectada(MotivoNoRecoleccion.Temperatura);

        var litros = aforo.CalcularLitros(alturaCm);
        return new ResultadoEvaluacion(
            EstadoRecoleccion.Recolectada,
            null,
            litros,
            leche.Gramos(litros),
            leche.ValorCop(litros, temperaturaC));
    }
}
