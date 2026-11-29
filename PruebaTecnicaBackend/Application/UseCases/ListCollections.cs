using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Application.Configuration;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Application.Ports.Outbound;

namespace PruebaTecnicaBackend.Application.UseCases;

public sealed class ListCollections(
    ITripRepository repository,
    ICatalog catalog,
    IOptions<BusinessRulesOptions> rules,
    TimeProvider clock) : IListCollections
{
    public async Task<ListCollectionsResult> ExecuteAsync(ListCollectionsQuery q, CancellationToken ct)
    {
        var trip = await repository.GetTripAsync(q.TripId, ct);
        if (trip is null || trip.Route != q.User.Route)
            return new ListCollectionsResult.NotFound();

        var errors = new List<FieldError>();
        var page = q.Page ?? 1;
        var pageSize = q.PageSize ?? rules.Value.MaxPageSize;
        if (page < 1)
            errors.Add(new(ContractFields.Page, "La página debe ser 1 o mayor."));
        if (pageSize < 1 || pageSize > rules.Value.MaxPageSize)
            errors.Add(new(ContractFields.PageSize, $"El tamaño debe estar entre 1 y {rules.Value.MaxPageSize}."));
        if (errors.Count > 0)
            return new ListCollectionsResult.Invalid(errors);

        var density = catalog.GetMilkType(trip.MilkType).DensityGramsPerLiter;
        var result = await repository.ListAsync(trip.Id, q.Status, page, pageSize, ct);
        return new ListCollectionsResult.Ok(
            new TripView(trip, trip.Load(density)), result.Items, page, pageSize, result.Total, clock.GetUtcNow());
    }
}
