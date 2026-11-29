using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Application.Ports.Outbound;

public interface ITripRepository
{
    Task<Trip?> GetTripAsync(string tripId, CancellationToken ct);

    Task<MilkCollection?> FindByKeyAsync(string tripId, string tank, DateTimeOffset measurementEnd, CancellationToken ct);

    Task<SaveResult> SaveAsync(MilkCollection collection, CancellationToken ct);

    Task<CollectionPage> ListAsync(string tripId, CollectionStatus? status, int page, int pageSize, CancellationToken ct);
}

public abstract record SaveResult
{
    public sealed record Saved(MilkCollection Collection) : SaveResult;
    public sealed record Duplicate(MilkCollection Existing) : SaveResult;
    public sealed record DoesNotFit(int RemainingLiters) : SaveResult;
}

public sealed record CollectionPage(IReadOnlyList<MilkCollection> Items, int Total);
