namespace Infrastructure.Entities;

public sealed class MilkTypeEntity
{
    public string Code { get; set; } = "";
    public int DensityGramsPerLiter { get; set; }
    public int PriceCopPerLiter { get; set; }
    public int ColdBonusCopPerLiter { get; set; }
    public decimal ColdBonusMaxTemperatureC { get; set; }
    public decimal MaxAcceptedTemperatureC { get; set; }
}

public sealed class TankerTruckEntity
{
    public string Plate { get; set; } = "";
    public int CapacityLiters { get; set; }
    public int PayloadKg { get; set; }
}

public sealed class FarmTankEntity
{
    public string Code { get; set; } = "";
    public string Route { get; set; } = "";
    public string Farm { get; set; } = "";
    public string FarmerId { get; set; } = "";
    public List<CalibrationRowEntity> CalibrationRows { get; set; } = [];
}

public sealed class CalibrationRowEntity
{
    public string TankCode { get; set; } = "";
    public decimal HeightCm { get; set; }
    public int Liters { get; set; }
}

public sealed class UserEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "";
    public string Route { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class TripEntity
{
    public string Id { get; set; } = "";
    public string Route { get; set; } = "";
    public string Plate { get; set; } = "";
    public string MilkType { get; set; } = "";
    public int CapacityLiters { get; set; }
    public long PayloadGrams { get; set; }
    public long LoadedLiters { get; set; }
    public long LoadedGrams { get; set; }
}

public sealed class CollectionEntity
{
    public Guid Id { get; set; }
    public string TripId { get; set; } = "";
    public string Tank { get; set; } = "";
    public string Farm { get; set; } = "";
    public string MaskedFarmerId { get; set; } = "";
    public string Status { get; set; } = "";
    public string? Reason { get; set; }
    public decimal HeightCm { get; set; }
    public decimal TemperatureC { get; set; }
    public string Antibiotic { get; set; } = "";
    public int Liters { get; set; }
    public long Grams { get; set; }
    public long ValueCop { get; set; }
    public DateTimeOffset MeasurementEnd { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
