namespace PruebaTecnicaBackend.Domain.Model;

public sealed class Trip
{
    public required string Id { get; init; }
    public required string Route { get; init; }
    public required string Plate { get; init; }
    public required string MilkType { get; init; }
    public required int CapacityLiters { get; init; }
    public required long PayloadGrams { get; init; }
    public long LoadedLiters { get; init; }
    public long LoadedGrams { get; init; }

    public TripLoad Load(int densityGramsPerLiter) =>
        new(LoadedLiters, LoadedGrams, CapacityLiters, PayloadGrams, densityGramsPerLiter);
}
