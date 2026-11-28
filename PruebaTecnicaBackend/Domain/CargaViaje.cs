namespace PruebaTecnicaBackend.Domain;

/// <summary>
/// Estado de carga de un viaje. Un tanque cabe solo si se respetan las DOS restricciones del carrotanque:
/// capacidad en litros y carga útil en kilogramos. Con densidad 1.032 kg/L, la carga útil de TUB-209
/// (20500 kg) se agota en 19864 L, antes de los 20000 L de capacidad. La v1 solo validaba litros.
/// Los kilogramos se llevan en gramos enteros (litros × g/L) para no acumular error de redondeo.
/// </summary>
public readonly record struct CargaViaje(
    long Litros,
    long Gramos,
    int CapacidadLitros,
    long CargaUtilGramos,
    int DensidadGramosPorLitro)
{
    public bool Cabe(int litros, long gramos) =>
        Litros + litros <= CapacidadLitros && Gramos + gramos <= CargaUtilGramos;

    /// <summary>Litros que aún caben: el menor entre lo que permite la capacidad y lo que permite el peso.</summary>
    public int RestanteLitros
    {
        get
        {
            var porCapacidad = CapacidadLitros - Litros;
            var porPeso = (CargaUtilGramos - Gramos) / DensidadGramosPorLitro;
            return (int)Math.Max(0, Math.Min(porCapacidad, porPeso));
        }
    }

    public decimal Kg => Medidas.GramosAKg(Gramos);

    public decimal CargaUtilKg => Medidas.GramosAKg(CargaUtilGramos);

    public decimal RestanteKg => Medidas.GramosAKg(CargaUtilGramos - Gramos);
}
