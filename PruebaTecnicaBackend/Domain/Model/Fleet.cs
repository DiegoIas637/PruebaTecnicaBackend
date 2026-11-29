namespace PruebaTecnicaBackend.Domain.Model;

public sealed record FarmTank(string Code, string Route, string Farm, string FarmerId, CalibrationTable Calibration)
{
    public string MaskedFarmerId =>
        "XXXX" + (FarmerId.Length <= 4 ? FarmerId : FarmerId[^4..]);
}

public sealed record TankerTruck(string Plate, int CapacityLiters, int PayloadKg)
{
    public long PayloadGrams => (long)PayloadKg * 1000;
}
