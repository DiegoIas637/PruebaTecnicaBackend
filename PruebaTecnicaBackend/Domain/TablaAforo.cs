namespace PruebaTecnicaBackend.Domain;

/// <summary>
/// Tabla de aforo de un tanque: litros para ciertas alturas de varilla. Entre dos filas se interpola
/// de forma lineal y el resultado se redondea al entero más cercano (mitad hacia arriba).
/// La primera fila es el nivel del agitador y la última, la altura máxima del tanque.
/// </summary>
public sealed class TablaAforo
{
    private readonly (int AlturaDecimas, int Litros)[] _filas;

    public TablaAforo(IEnumerable<(decimal AlturaCm, int Litros)> filas)
    {
        _filas = filas.Select(f => (Medidas.ADecimas(f.AlturaCm), f.Litros)).ToArray();
        if (_filas.Length < 2)
            throw new ArgumentException("La tabla de aforo necesita al menos dos filas.", nameof(filas));
        for (var i = 1; i < _filas.Length; i++)
        {
            if (_filas[i].AlturaDecimas <= _filas[i - 1].AlturaDecimas)
                throw new ArgumentException("Las alturas de la tabla deben ser estrictamente crecientes.", nameof(filas));
            if (_filas[i].Litros < _filas[i - 1].Litros)
                throw new ArgumentException("Los litros de la tabla no pueden decrecer.", nameof(filas));
        }
    }

    public decimal AlturaMinimaCm => _filas[0].AlturaDecimas / 10m;

    public decimal AlturaMaximaCm => _filas[^1].AlturaDecimas / 10m;

    public bool EstaPorDebajoDelAgitador(decimal alturaCm) => alturaCm < AlturaMinimaCm;

    public bool SuperaAlturaMaxima(decimal alturaCm) => alturaCm > AlturaMaximaCm;

    /// <summary>Litros para una altura dentro de [mínima, máxima]. Usa aritmética entera: sin errores de flotante.</summary>
    public int CalcularLitros(decimal alturaCm)
    {
        var h = Medidas.ADecimas(alturaCm);
        if (h < _filas[0].AlturaDecimas || h > _filas[^1].AlturaDecimas)
            throw new ArgumentOutOfRangeException(nameof(alturaCm), "La altura está fuera de la tabla de aforo.");

        for (var i = 0; i < _filas.Length - 1; i++)
        {
            var (h0, l0) = _filas[i];
            var (h1, l1) = _filas[i + 1];
            if (h > h1) continue;
            if (h == h0) return l0;

            // l0 + (h-h0)/(h1-h0) * (l1-l0), con la fracción redondeada mitad hacia arriba (no negativa).
            long numerador = (long)(h - h0) * (l1 - l0);
            long denominador = h1 - h0;
            return l0 + (int)((2 * numerador + denominador) / (2 * denominador));
        }

        return _filas[^1].Litros;
    }
}
