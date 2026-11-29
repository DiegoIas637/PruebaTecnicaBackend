namespace PruebaTecnicaBackend.Dominio.Modelo;

public enum Antibiotico { Negativo, Positivo }

public enum EstadoRecoleccion { Recolectada, NoRecolectada }

public enum MotivoNoRecoleccion { AlturaMinima, Antibiotico, Temperatura }

public static class Medidas
{
    public static bool TieneMaximoUnDecimal(decimal valor)
    {
        var porDiez = valor * 10m;
        return porDiez == decimal.Truncate(porDiez);
    }

    public static int ADecimas(decimal valor)
    {
        if (!TieneMaximoUnDecimal(valor))
            throw new ArgumentException("El valor debe tener como máximo un decimal.", nameof(valor));
        return (int)(valor * 10m);
    }

    public static decimal GramosAKg(long gramos)
    {
        if (gramos < 0) gramos = 0;
        return ((gramos + 50) / 100) / 10m;
    }
}
