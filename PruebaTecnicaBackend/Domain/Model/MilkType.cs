namespace PruebaTecnicaBackend.Domain.Model;

public sealed record MilkType(
    string Code,
    int DensityGramsPerLiter,
    int PriceCopPerLiter,
    int ColdBonusCopPerLiter,
    decimal ColdBonusMaxTemperatureC,
    decimal MaxAcceptedTemperatureC)
{
    public long ValueCop(int liters, decimal temperatureC)
    {
        var perLiter = PriceCopPerLiter + (temperatureC <= ColdBonusMaxTemperatureC ? ColdBonusCopPerLiter : 0);
        return (long)liters * perLiter;
    }

    public long Grams(int liters) => (long)liters * DensityGramsPerLiter;
}
