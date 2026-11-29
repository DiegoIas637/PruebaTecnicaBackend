using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Application.Ports.Inbound;

public interface IListCollections
{
    Task<ListCollectionsResult> ExecuteAsync(ListCollectionsQuery query, CancellationToken ct);
}

public sealed record ListCollectionsQuery(
    string TripId, SessionUser User, CollectionStatus? Status, int? Page, int? PageSize);

public sealed record TripView(Trip Trip, TripLoad Load);

public abstract record ListCollectionsResult
{
    public sealed record Ok(
        TripView View, IReadOnlyList<MilkCollection> Items, int Page, int PageSize, int Total, DateTimeOffset CalculatedAt) : ListCollectionsResult;
    public sealed record Invalid(IReadOnlyList<FieldError> Errors) : ListCollectionsResult;
    public sealed record NotFound : ListCollectionsResult;
}
