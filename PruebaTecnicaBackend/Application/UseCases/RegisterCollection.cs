using Microsoft.Extensions.Options;
using PruebaTecnicaBackend.Application.Configuration;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Application.Ports.Outbound;
using PruebaTecnicaBackend.Domain.Model;
using PruebaTecnicaBackend.Domain.Services;

namespace PruebaTecnicaBackend.Application.UseCases;

public sealed class RegisterCollection(
    ITripRepository repository,
    ICatalog catalog,
    IOptions<BusinessRulesOptions> rules,
    TimeProvider clock,
    ILogger<RegisterCollection> log) : IRegisterCollection
{
    public async Task<RegisterCollectionResult> ExecuteAsync(RegisterCollectionCommand c, CancellationToken ct)
    {
        var trip = await repository.GetTripAsync(c.TripId, ct);
        if (trip is null || trip.Route != c.User.Route)
            return new RegisterCollectionResult.NotFound("viaje");

        var now = clock.GetUtcNow();
        var errors = RegistrationValidator.Validate(c, now, rules.Value);
        if (errors.Count > 0)
            return new RegisterCollectionResult.Invalid(errors);

        var tank = catalog.FindTank(trip.Route, c.Tank!.Trim());
        if (tank is null)
            return new RegisterCollectionResult.NotFound("tanque");

        if (tank.Calibration.ExceedsMaximumHeight(c.HeightCm!.Value))
            return new RegisterCollectionResult.Invalid([new FieldError(ContractFields.HeightCm,
                $"La altura máxima del tanque {tank.Code} es {tank.Calibration.MaximumHeightCm:0.0} cm.")]);

        var existing = await repository.FindByKeyAsync(trip.Id, tank.Code, c.MeasurementEnd!.Value, ct);
        if (existing is not null)
            return new RegisterCollectionResult.Created(existing, IsReplay: true);

        var milk = catalog.GetMilkType(trip.MilkType);
        var evaluation = CollectionPolicy.Evaluate(tank.Calibration, milk, c.HeightCm.Value, c.TemperatureC!.Value, c.Antibiotic!.Value);

        var collection = new MilkCollection
        {
            Id = Guid.CreateVersion7(now),
            TripId = trip.Id,
            Tank = tank.Code,
            Farm = tank.Farm,
            MaskedFarmerId = tank.MaskedFarmerId,
            Status = evaluation.Status,
            Reason = evaluation.Reason,
            HeightCm = c.HeightCm.Value,
            TemperatureC = c.TemperatureC.Value,
            Antibiotic = c.Antibiotic.Value,
            Liters = evaluation.Liters,
            Grams = evaluation.Grams,
            ValueCop = evaluation.ValueCop,
            MeasurementEnd = c.MeasurementEnd.Value,
            RecordedAt = c.RecordedAt!.Value,
            ReceivedAt = now,
        };

        var saved = await repository.SaveAsync(collection, ct);
        switch (saved)
        {
            case SaveResult.Saved s:
                log.LogInformation("Collection registered trip={Trip} tank={Tank} status={Status} reason={Reason} liters={Liters}",
                    s.Collection.TripId, s.Collection.Tank, s.Collection.Status, s.Collection.Reason, s.Collection.Liters);
                return new RegisterCollectionResult.Created(s.Collection, IsReplay: false);
            case SaveResult.Duplicate d:
                return new RegisterCollectionResult.Created(d.Existing, IsReplay: true);
            case SaveResult.DoesNotFit n:
                log.LogInformation("Collection rejected by capacity trip={Trip} tank={Tank} liters={Liters} remaining={Remaining}",
                    trip.Id, tank.Code, evaluation.Liters, n.RemainingLiters);
                return new RegisterCollectionResult.DoesNotFit(n.RemainingLiters);
            default:
                throw new InvalidOperationException("Unexpected persistence result.");
        }
    }
}
