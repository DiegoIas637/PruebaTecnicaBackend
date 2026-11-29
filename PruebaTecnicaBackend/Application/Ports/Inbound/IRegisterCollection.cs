using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Application.Ports.Inbound;

public interface IRegisterCollection
{
    Task<RegisterCollectionResult> ExecuteAsync(RegisterCollectionCommand command, CancellationToken ct);
}

public sealed record RegisterCollectionCommand(
    string TripId,
    SessionUser User,
    string? Tank,
    decimal? HeightCm,
    decimal? TemperatureC,
    AntibioticTest? Antibiotic,
    DateTimeOffset? MeasurementEnd,
    DateTimeOffset? RecordedAt);

public abstract record RegisterCollectionResult
{
    public sealed record Created(MilkCollection Collection, bool IsReplay) : RegisterCollectionResult;
    public sealed record Invalid(IReadOnlyList<FieldError> Errors) : RegisterCollectionResult;
    public sealed record NotFound(string Resource) : RegisterCollectionResult;
    public sealed record DoesNotFit(int RemainingLiters) : RegisterCollectionResult;
}
