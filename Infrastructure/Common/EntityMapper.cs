using Domain.Models;
using Infrastructure.Entities;

namespace Infrastructure.Common;

public static class EntityMapper
{
    public static Trip ToDomain(this TripEntity e) => new()
    {
        Id = e.Id,
        Route = e.Route,
        Plate = e.Plate,
        MilkType = e.MilkType,
        CapacityLiters = e.CapacityLiters,
        PayloadGrams = e.PayloadGrams,
        LoadedLiters = e.LoadedLiters,
        LoadedGrams = e.LoadedGrams,
    };

    public static MilkCollection ToDomain(this CollectionEntity e) => new()
    {
        Id = e.Id,
        TripId = e.TripId,
        Tank = e.Tank,
        Farm = e.Farm,
        MaskedFarmerId = e.MaskedFarmerId,
        Status = Enum.Parse<CollectionStatus>(e.Status),
        Reason = e.Reason is null ? null : Enum.Parse<RejectionReason>(e.Reason),
        HeightCm = e.HeightCm,
        TemperatureC = e.TemperatureC,
        Antibiotic = Enum.Parse<AntibioticTest>(e.Antibiotic),
        Liters = e.Liters,
        Grams = e.Grams,
        ValueCop = e.ValueCop,
        MeasurementEnd = e.MeasurementEnd,
        RecordedAt = e.RecordedAt,
        ReceivedAt = e.ReceivedAt,
    };

    public static CollectionEntity ToEntity(this MilkCollection c) => new()
    {
        Id = c.Id,
        TripId = c.TripId,
        Tank = c.Tank,
        Farm = c.Farm,
        MaskedFarmerId = c.MaskedFarmerId,
        Status = c.Status.ToString(),
        Reason = c.Reason?.ToString(),
        HeightCm = c.HeightCm,
        TemperatureC = c.TemperatureC,
        Antibiotic = c.Antibiotic.ToString(),
        Liters = c.Liters,
        Grams = c.Grams,
        ValueCop = c.ValueCop,
        MeasurementEnd = c.MeasurementEnd,
        RecordedAt = c.RecordedAt,
        ReceivedAt = c.ReceivedAt,
    };

    public static User ToDomain(this UserEntity e) =>
        new(e.Id, e.Username, e.PasswordHash, e.Role, e.Route, e.IsActive);

    public static MilkType ToDomain(this MilkTypeEntity e) =>
        new(e.Code, e.DensityGramsPerLiter, e.PriceCopPerLiter, e.ColdBonusCopPerLiter, e.ColdBonusMaxTemperatureC, e.MaxAcceptedTemperatureC);

    public static FarmTank ToDomain(this FarmTankEntity e) =>
        new(e.Code, e.Route, e.Farm, e.FarmerId,
            new CalibrationTable(e.CalibrationRows.OrderBy(r => r.HeightCm).Select(r => (r.HeightCm, r.Liters))));
}
