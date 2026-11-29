using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PruebaTecnicaBackend.Adapters.Outbound.Catalog;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Outbound.Persistence;

public sealed class SeedOptions
{
    public const string Section = "Seed";

    public string DemoFilePath { get; set; } = "Data/demo.json";

    public bool SeedDemo { get; set; }

    public int HistoryCollections { get; set; }

    public int PerformanceTrips { get; set; }
}

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(AppDbContext db, JsonCatalog catalog, SeedOptions options, TimeProvider clock, string contentRoot)
    {
        await db.Database.EnsureCreatedAsync();
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER IF NOT EXISTS trg_collections_no_update BEFORE UPDATE ON collections " +
                "BEGIN SELECT RAISE(ABORT, 'Collections are immutable'); END;");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TRIGGER IF NOT EXISTS trg_collections_no_delete BEFORE DELETE ON collections " +
                "BEGIN SELECT RAISE(ABORT, 'Collections are immutable'); END;");
        }

        if (options.SeedDemo)
            await SeedDemoAsync(db, catalog, Path.Combine(contentRoot, options.DemoFilePath));
        if (options.PerformanceTrips > 0)
            await SeedPerformanceTripsAsync(db, catalog, options.PerformanceTrips);
        if (options.HistoryCollections > 0)
            await SeedHistoryAsync(db, catalog, options.HistoryCollections, clock);
    }

    private static Trip NewTrip(JsonCatalog catalog, string id, string route, string plate, string milkType)
    {
        var truck = catalog.GetTruck(plate);
        return new Trip
        {
            Id = id, Route = route, Plate = plate, MilkType = milkType,
            CapacityLiters = truck.CapacityLiters, PayloadGrams = truck.PayloadGrams,
        };
    }

    private static async Task SeedDemoAsync(AppDbContext db, JsonCatalog catalog, string demoFilePath)
    {
        using var stream = File.OpenRead(demoFilePath);
        var demo = JsonSerializer.Deserialize<DemoDto>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        foreach (var t in demo.Trips)
        {
            if (await db.Trips.AnyAsync(x => x.Id == t.Id))
                continue;

            var milk = catalog.GetMilkType(t.MilkType);
            var collections = new List<MilkCollection>();
            foreach (var c in t.Collections)
            {
                var tank = catalog.FindTank(t.Route, c.Tank)
                           ?? throw new InvalidOperationException($"Tank {c.Tank} is not in the catalog.");
                collections.Add(new MilkCollection
                {
                    Id = Guid.CreateVersion7(c.RecordedAt), TripId = t.Id, Tank = tank.Code, Farm = tank.Farm,
                    MaskedFarmerId = tank.MaskedFarmerId, Status = CollectionStatus.Collected,
                    HeightCm = c.HeightCm, TemperatureC = c.TemperatureC, Antibiotic = AntibioticTest.Negative,
                    Liters = c.Liters, Grams = milk.Grams(c.Liters), ValueCop = milk.ValueCop(c.Liters, c.TemperatureC),
                    MeasurementEnd = c.RecordedAt.AddMinutes(-6), RecordedAt = c.RecordedAt, ReceivedAt = c.RecordedAt,
                });
            }

            var trip = NewTrip(catalog, t.Id, t.Route, t.Plate, t.MilkType);
            db.Trips.Add(new Trip
            {
                Id = trip.Id, Route = trip.Route, Plate = trip.Plate, MilkType = trip.MilkType,
                CapacityLiters = trip.CapacityLiters, PayloadGrams = trip.PayloadGrams,
                LoadedLiters = collections.Sum(x => (long)x.Liters),
                LoadedGrams = collections.Sum(x => x.Grams),
            });
            db.Collections.AddRange(collections);
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedPerformanceTripsAsync(AppDbContext db, JsonCatalog catalog, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var id = $"V-PERF-{i:00}";
            if (!await db.Trips.AnyAsync(t => t.Id == id))
                db.Trips.Add(NewTrip(catalog, id, "R07", "TUB-209", "VACA"));
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedHistoryAsync(AppDbContext db, JsonCatalog catalog, int total, TimeProvider clock)
    {
        if (await db.Collections.CountAsync() >= total)
            return;

        var tank = catalog.FindTank("R03", "T-0901")!;
        var milk = catalog.GetMilkType("VACA");
        const int perTrip = 60;
        var start = clock.GetUtcNow().AddDays(-400);
        var created = 0;
        db.ChangeTracker.AutoDetectChangesEnabled = false;

        for (var t = 0; created < total; t++)
        {
            var tripId = $"V-HIST-{t:0000}";
            if (!await db.Trips.AnyAsync(x => x.Id == tripId))
                db.Trips.Add(NewTrip(catalog, tripId, "R03", "TUB-209", "VACA"));

            for (var i = 0; i < perTrip && created < total; i++, created++)
            {
                var end = start.AddMinutes(t * 600 + i * 7);
                db.Collections.Add(new MilkCollection
                {
                    Id = Guid.CreateVersion7(end), TripId = tripId, Tank = tank.Code, Farm = tank.Farm,
                    MaskedFarmerId = tank.MaskedFarmerId, Status = CollectionStatus.Collected,
                    HeightCm = 45.0m, TemperatureC = 4.2m, Antibiotic = AntibioticTest.Negative,
                    Liters = 601, Grams = milk.Grams(601), ValueCop = milk.ValueCop(601, 4.2m),
                    MeasurementEnd = end, RecordedAt = end.AddMinutes(3), ReceivedAt = end.AddMinutes(4),
                });
            }

            if (t % 80 == 79)
            {
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
        }

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    private sealed record DemoDto(List<DemoTrip> Trips);
    private sealed record DemoTrip(string Id, string Route, string Plate, string MilkType, List<DemoCollection> Collections);
    private sealed record DemoCollection(string Tank, decimal HeightCm, int Liters, decimal TemperatureC, DateTimeOffset RecordedAt);
}
