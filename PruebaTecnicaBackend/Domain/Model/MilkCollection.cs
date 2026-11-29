namespace PruebaTecnicaBackend.Domain.Model;

public sealed class MilkCollection
{
    public required Guid Id { get; init; }
    public required string TripId { get; init; }
    public required string Tank { get; init; }
    public required string Farm { get; init; }
    public required string MaskedFarmerId { get; init; }
    public required CollectionStatus Status { get; init; }
    public RejectionReason? Reason { get; init; }
    public required decimal HeightCm { get; init; }
    public required decimal TemperatureC { get; init; }
    public required AntibioticTest Antibiotic { get; init; }
    public required int Liters { get; init; }
    public required long Grams { get; init; }
    public required long ValueCop { get; init; }
    public required DateTimeOffset MeasurementEnd { get; init; }
    public required DateTimeOffset RecordedAt { get; init; }
    public required DateTimeOffset ReceivedAt { get; init; }
}
