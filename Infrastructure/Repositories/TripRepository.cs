using Domain.Interfaces;
using Domain.Models;
using Infrastructure.Common;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class TripRepository(AppDbContext db, ICatalogRepository catalog) : ITripRepository
{
    public async Task<Trip?> GetTripAsync(string tripId, CancellationToken ct) =>
        (await db.Trips.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tripId, ct))?.ToDomain();

    public async Task<MilkCollection?> FindByKeyAsync(string tripId, string tank, DateTimeOffset measurementEnd, CancellationToken ct) =>
        (await db.Collections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TripId == tripId && c.Tank == tank && c.MeasurementEnd == measurementEnd, ct))?.ToDomain();

    public Task<SaveResult> SaveAsync(MilkCollection collection, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(() => SaveInTransactionAsync(collection, ct));
    }

    private async Task<SaveResult> SaveInTransactionAsync(MilkCollection collection, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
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
                await tx.RollbackAsync(ct);
                var trip = (await db.Trips.AsNoTracking().FirstAsync(t => t.Id == collection.TripId, ct)).ToDomain();
                var milk = await catalog.GetMilkTypeAsync(trip.MilkType, ct);
                return new SaveResult.DoesNotFit(trip.Load(milk.DensityGramsPerLiter).RemainingLiters);
            }
        }

        db.Collections.Add(collection.ToEntity());
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new SaveResult.Saved(collection);
        }
        catch (DbUpdateException ex) when (SqlServerErrors.IsUniqueViolation(ex))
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
        {
            var value = s.ToString();
            query = query.Where(c => c.Status == value);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(c => c.RecordedAt).ThenByDescending(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return new CollectionPage(items.Select(c => c.ToDomain()).ToList(), total);
    }
}
