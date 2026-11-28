namespace PruebaTecnicaBackend.Domain;

public enum Antibiotico { Negativo, Positivo }

public enum EstadoRecoleccion { Recolectada, NoRecolectada }

public enum MotivoNoRecoleccion { AlturaMinima, Antibiotico, Temperatura }

/// <summary>Redondeos y escalas compartidos por las reglas. Todo en aritmética entera o decimal, nunca double.</summary>
public static class Medidas
{
    /// <summary>true si el valor tiene como máximo un decimal (20.9 sí, 20.95 no).</summary>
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

    /// <summary>Gramos a kilogramos con un decimal, mitad hacia arriba (solo para valores no negativos).</summary>
    public static decimal GramosAKg(long gramos)
    {
        if (gramos < 0) gramos = 0;
        return ((gramos + 50) / 100) / 10m;
    }
}
