namespace PruebaTecnicaBackend.Domain.Model;

public readonly record struct TripLoad(
    long Liters,
    long Grams,
    int CapacityLiters,
    long PayloadGrams,
    int DensityGramsPerLiter)
{
    public bool Fits(int liters, long grams) =>
        Liters + liters <= CapacityLiters && Grams + grams <= PayloadGrams;

    public int RemainingLiters
    {
        get
        {
            var byCapacity = CapacityLiters - Liters;
            var byWeight = (PayloadGrams - Grams) / DensityGramsPerLiter;
            return (int)Math.Max(0, Math.Min(byCapacity, byWeight));
        }
    }

    public decimal Kg => Measurements.GramsToKg(Grams);

    public decimal PayloadKg => Measurements.GramsToKg(PayloadGrams);

    public decimal RemainingKg => Measurements.GramsToKg(PayloadGrams - Grams);
}
