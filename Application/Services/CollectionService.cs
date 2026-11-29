using Application.Configurations;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Interfaces;
using Domain.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Services;

public sealed class CollectionService(
    ITripRepository trips,
    ICatalogRepository catalog,
    IOptions<BusinessRulesOptions> rules,
    TimeProvider clock,
    ILogger<CollectionService> log) : ICollectionService
{
    public async Task<RegisterCollectionResult> RegisterAsync(
        string tripId, RegisterCollectionRequest request, SessionUser user, CancellationToken ct)
    {
        var trip = await GetTripOfUserAsync(tripId, user, ct);

        var now = clock.GetUtcNow();
        var input = RegistrationValidator.Validate(request, now, rules.Value, out var errors)
                    ?? throw new ValidationException(errors);

        var tank = await catalog.FindTankAsync(trip.Route, input.Tank, ct)
                   ?? throw new NotFoundException("tanque");

        if (tank.Calibration.ExceedsMaximumHeight(input.HeightCm))
            throw new ValidationException(ContractFields.HeightCm,
                $"La altura máxima del tanque {tank.Code} es {tank.Calibration.MaximumHeightCm:0.0} cm.");

        var existing = await trips.FindByKeyAsync(trip.Id, tank.Code, input.MeasurementEnd, ct);
        if (existing is not null)
            return new RegisterCollectionResult(ToResponse(existing), IsReplay: true);

        var milk = await catalog.GetMilkTypeAsync(trip.MilkType, ct);
        var evaluation = CollectionPolicy.Evaluate(tank.Calibration, milk, input.HeightCm, input.TemperatureC, input.Antibiotic);

        var collection = new MilkCollection
        {
            Id = Guid.CreateVersion7(now),
            TripId = trip.Id,
            Tank = tank.Code,
            Farm = tank.Farm,
            MaskedFarmerId = tank.MaskedFarmerId,
            Status = evaluation.Status,
            Reason = evaluation.Reason,
            HeightCm = input.HeightCm,
            TemperatureC = input.TemperatureC,
            Antibiotic = input.Antibiotic,
            Liters = evaluation.Liters,
            Grams = evaluation.Grams,
            ValueCop = evaluation.ValueCop,
            MeasurementEnd = input.MeasurementEnd,
            RecordedAt = input.RecordedAt,
            ReceivedAt = now,
        };

        switch (await trips.SaveAsync(collection, ct))
        {
            case SaveResult.Saved saved:
                log.LogInformation("Collection registered trip={Trip} tank={Tank} status={Status} reason={Reason} liters={Liters}",
                    saved.Collection.TripId, saved.Collection.Tank, saved.Collection.Status, saved.Collection.Reason, saved.Collection.Liters);
                return new RegisterCollectionResult(ToResponse(saved.Collection), IsReplay: false);
            case SaveResult.Duplicate duplicate:
                return new RegisterCollectionResult(ToResponse(duplicate.Existing), IsReplay: true);
            case SaveResult.DoesNotFit doesNotFit:
                log.LogInformation("Collection rejected by capacity trip={Trip} tank={Tank} liters={Liters} remaining={Remaining}",
                    trip.Id, tank.Code, evaluation.Liters, doesNotFit.RemainingLiters);
                throw new DoesNotFitException(doesNotFit.RemainingLiters);
            default:
                throw new InvalidOperationException("Unexpected persistence result.");
        }
    }

    public async Task<CollectionPageResponse> ListAsync(
        string tripId, ListCollectionsQuery query, SessionUser user, CancellationToken ct)
    {
        var trip = await GetTripOfUserAsync(tripId, user, ct);

        var errors = new List<FieldError>();
        CollectionStatus? status = null;
        if (!string.IsNullOrEmpty(query.Status))
        {
            if (ContractValues.TryParseStatus(query.Status, out var parsed))
                status = parsed;
            else
                errors.Add(new(ContractFields.Status, "El estado debe ser RECOLECTADA o NO_RECOLECTADA."));
        }

        var page = query.Page ?? 1;
        var pageSize = query.PageSize ?? rules.Value.MaxPageSize;
        if (page < 1)
            errors.Add(new(ContractFields.Page, "La página debe ser 1 o mayor."));
        if (pageSize < 1 || pageSize > rules.Value.MaxPageSize)
            errors.Add(new(ContractFields.PageSize, $"El tamaño debe estar entre 1 y {rules.Value.MaxPageSize}."));
        if (errors.Count > 0)
            throw new ValidationException(errors);

        var milk = await catalog.GetMilkTypeAsync(trip.MilkType, ct);
        var result = await trips.ListAsync(trip.Id, status, page, pageSize, ct);
        return new CollectionPageResponse(
            ToResponse(trip, trip.Load(milk.DensityGramsPerLiter)),
            result.Items.Select(ToResponse).ToList(),
            page, pageSize, result.Total, clock.GetUtcNow());
    }

    private async Task<Trip> GetTripOfUserAsync(string tripId, SessionUser user, CancellationToken ct)
    {
        var trip = await trips.GetTripAsync(tripId, ct);
        if (trip is null || trip.Route != user.Route)
            throw new NotFoundException("viaje");
        return trip;
    }

    private static CollectionResponse ToResponse(MilkCollection c) => new(
        c.Id.ToString(), c.TripId, c.Tank, c.Farm, new FarmerResponse(c.MaskedFarmerId),
        ContractValues.Of(c.Status), ContractValues.Of(c.Reason), c.HeightCm, c.TemperatureC, ContractValues.Of(c.Antibiotic),
        c.Liters, Measurements.GramsToKg(c.Grams), c.ValueCop, c.MeasurementEnd, c.RecordedAt, c.ReceivedAt);

    private static TripLoadResponse ToResponse(Trip trip, TripLoad load) => new(
        trip.Id, trip.Plate, load.Liters, load.Kg, load.CapacityLiters, load.PayloadKg, load.RemainingLiters, load.RemainingKg);
}
