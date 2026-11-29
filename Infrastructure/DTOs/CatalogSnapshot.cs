using Domain.Models;

namespace Infrastructure.DTOs;

public sealed record CatalogSnapshot(
    IReadOnlyDictionary<string, MilkType> MilkTypes,
    IReadOnlyDictionary<(string Route, string Code), FarmTank> Tanks);
