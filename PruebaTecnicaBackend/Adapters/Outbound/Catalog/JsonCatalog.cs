using System.Text.Json;
using PruebaTecnicaBackend.Application.Ports.Outbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Outbound.Catalog;

public sealed class JsonCatalog : ICatalog
{
    private readonly Dictionary<string, MilkType> _milkTypes;
    private readonly Dictionary<string, TankerTruck> _trucks;
    private readonly Dictionary<(string Route, string Code), FarmTank> _tanks;

    private JsonCatalog(
        Dictionary<string, MilkType> milkTypes,
        Dictionary<string, TankerTruck> trucks,
        Dictionary<(string, string), FarmTank> tanks)
    {
        _milkTypes = milkTypes;
        _trucks = trucks;
        _tanks = tanks;
    }

    public MilkType GetMilkType(string code) =>
        _milkTypes.TryGetValue(code, out var m) ? m : throw new InvalidOperationException($"Unknown milk type: {code}.");

    public TankerTruck GetTruck(string plate) =>
        _trucks.TryGetValue(plate, out var t) ? t : throw new InvalidOperationException($"Unknown tanker truck: {plate}.");

    public FarmTank? FindTank(string route, string code) =>
        _tanks.TryGetValue((route, code.ToUpperInvariant()), out var t) ? t : null;

    public static JsonCatalog Load(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        var dto = JsonSerializer.Deserialize<CatalogDto>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                  ?? throw new InvalidOperationException("Empty catalog.");

        var milkTypes = dto.MilkTypes.ToDictionary(
            m => m.Code,
            m => new MilkType(m.Code, m.DensityGramsPerLiter, m.PriceCopPerLiter, m.ColdBonusCopPerLiter,
                m.ColdBonusMaxTemperatureC, m.MaxAcceptedTemperatureC));
        var trucks = dto.TankerTrucks.ToDictionary(t => t.Plate, t => new TankerTruck(t.Plate, t.CapacityLiters, t.PayloadKg));
        var tanks = dto.Tanks.ToDictionary(
            t => (t.Route, t.Code.ToUpperInvariant()),
            t => new FarmTank(t.Code.ToUpperInvariant(), t.Route, t.Farm, t.FarmerId,
                new CalibrationTable(t.Calibration.Select(r => (r[0], (int)r[1])))));

        return new JsonCatalog(milkTypes, trucks, tanks);
    }

    private sealed record CatalogDto(List<MilkTypeDto> MilkTypes, List<TankerTruckDto> TankerTrucks, List<TankDto> Tanks);
    private sealed record MilkTypeDto(string Code, int DensityGramsPerLiter, int PriceCopPerLiter, int ColdBonusCopPerLiter,
        decimal ColdBonusMaxTemperatureC, decimal MaxAcceptedTemperatureC);
    private sealed record TankerTruckDto(string Plate, int CapacityLiters, int PayloadKg);
    private sealed record TankDto(string Code, string Route, string Farm, string FarmerId, List<decimal[]> Calibration);
}
