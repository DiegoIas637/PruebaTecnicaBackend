using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PruebaTecnicaBackend.Application.Ports.Outbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Outbound.Persistence;

public sealed class WriteGate
{
    public SemaphoreSlim Semaphore { get; } = new(1, 1);
}

public sealed class EfTripRepository(AppDbContext db, ICatalog catalog, WriteGate gate) : ITripRepository
{
    public Task<Trip?> GetTripAsync(string tripId, CancellationToken ct) =>
        db.Trips.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tripId, ct);

    public Task<MilkCollection?> FindByKeyAsync(string tripId, string tank, DateTimeOffset measurementEnd, CancellationToken ct) =>
        db.Collections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TripId == tripId && c.Tank == tank && c.MeasurementEnd == measurementEnd, ct);

    public async Task<SaveResult> SaveAsync(MilkCollection collection, CancellationToken ct)
    {
        await gate.Semaphore.WaitAsync(ct);
        try
        {
            return await SaveInTransactionAsync(collection, ct);
        }
        finally
        {
            gate.Semaphore.Release();
        }
    }

    private async Task<SaveResult> SaveInTransactionAsync(MilkCollection collection, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (collection.Status == CollectionStatus.Collected)
        {
            var liters = collection.Liters;
            var grams = collection.Grams;
            var updated = await db.Trips
                .Where(t => t.Id == collection.TripId
                            && t.LoadedLiters + liters <= t.CapacityLiters
                            && t.LoadedGrams + grams <= t.PayloadGrams)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.LoadedLiters, t => t.LoadedLiters + liters)
                    .SetProperty(t => t.LoadedGrams, t => t.LoadedGrams + grams), ct);

            if (updated == 0)
            {
                var trip = await db.Trips.AsNoTracking().FirstAsync(t => t.Id == collection.TripId, ct);
                await tx.RollbackAsync(ct);
                var density = catalog.GetMilkType(trip.MilkType).DensityGramsPerLiter;
                return new SaveResult.DoesNotFit(trip.Load(density).RemainingLiters);
            }
        }

        db.Collections.Add(collection);
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new SaveResult.Saved(collection);
        }
        catch (DbUpdateException ex) when (IsDuplicateKey(ex))
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var existing = await FindByKeyAsync(collection.TripId, collection.Tank, collection.MeasurementEnd, ct)
                           ?? throw new InvalidOperationException("Duplicate key without an existing row.", ex);
            return new SaveResult.Duplicate(existing);
        }
    }

    public async Task<CollectionPage> ListAsync(string tripId, CollectionStatus? status, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Collections.AsNoTracking().Where(c => c.TripId == tripId);
        if (status is { } s)
            query = query.Where(c => c.Status == s);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.RecordedAt).ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return new CollectionPage(items, total);
    }

    private static bool IsDuplicateKey(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 };
}
