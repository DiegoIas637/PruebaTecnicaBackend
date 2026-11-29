using Domain.Interfaces;
using Domain.Models;
using Infrastructure.Common;
using Infrastructure.Configuration;
using Infrastructure.Context;
using Infrastructure.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Infrastructure.Repositories;

public sealed class CatalogRepository(AppDbContext db, IMemoryCache cache, IOptions<CacheOptions> options) : ICatalogRepository
{
    public async Task<MilkType> GetMilkTypeAsync(string code, CancellationToken ct)
    {
        var snapshot = await GetSnapshotAsync(ct);
        return snapshot.MilkTypes.TryGetValue(code, out var milk)
            ? milk
            : throw new InvalidOperationException($"Unknown milk type: {code}.");
    }

    public async Task<FarmTank?> FindTankAsync(string route, string code, CancellationToken ct)
    {
        var snapshot = await GetSnapshotAsync(ct);
        return snapshot.Tanks.TryGetValue((route, code.ToUpperInvariant()), out var tank) ? tank : null;
    }

    private async Task<CatalogSnapshot> GetSnapshotAsync(CancellationToken ct)
    {
        if (cache.TryGetValue(CacheKeys.Catalog, out CatalogSnapshot? cached))
            return cached!;

        var milkTypes = await db.MilkTypes.AsNoTracking().ToListAsync(ct);
        var tanks = await db.FarmTanks.AsNoTracking().Include(t => t.CalibrationRows).AsSplitQuery().ToListAsync(ct);
        var snapshot = new CatalogSnapshot(
            milkTypes.ToDictionary(m => m.Code, m => m.ToDomain()),
            tanks.ToDictionary(t => (t.Route, t.Code.ToUpperInvariant()), t => t.ToDomain()));

        using var entry = cache.CreateEntry(CacheKeys.Catalog);
        entry.Value = snapshot;
        entry.Size = 1;
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(options.Value.CatalogDurationSeconds);
        return snapshot;
    }
}
