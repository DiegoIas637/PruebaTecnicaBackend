namespace PruebaTecnicaBackend.Dominio.Modelo;

public readonly record struct CargaViaje(
    long Litros,
    long Gramos,
    int CapacidadLitros,
    long CargaUtilGramos,
    int DensidadGramosPorLitro)
{
    public bool Cabe(int litros, long gramos) =>
        Litros + litros <= CapacidadLitros && Gramos + gramos <= CargaUtilGramos;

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
