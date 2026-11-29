using System.Text.Json.Serialization;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http;

public sealed class RegisterCollectionRequest
{
    [JsonPropertyName("tanque")]
    public string? Tank { get; set; }

    [JsonPropertyName("altura_cm")]
    public decimal? HeightCm { get; set; }

    [JsonPropertyName("temperatura_c")]
    public decimal? TemperatureC { get; set; }

    [JsonPropertyName("antibiotico")]
    public AntibioticTest? Antibiotic { get; set; }

    [JsonPropertyName("medicion_fin")]
    public DateTimeOffset? MeasurementEnd { get; set; }

    [JsonPropertyName("registrada_en")]
    public DateTimeOffset? RecordedAt { get; set; }
}

public sealed record FarmerResponse(
    [property: JsonPropertyName("cedula_enmascarada")] string MaskedId);

public sealed record CollectionResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("viaje")] string Trip,
    [property: JsonPropertyName("tanque")] string Tank,
    [property: JsonPropertyName("finca")] string Farm,
    [property: JsonPropertyName("ganadero")] FarmerResponse Farmer,
    [property: JsonPropertyName("estado")] CollectionStatus Status,
    [property: JsonPropertyName("motivo")] RejectionReason? Reason,
    [property: JsonPropertyName("altura_cm")] decimal HeightCm,
    [property: JsonPropertyName("temperatura_c")] decimal TemperatureC,
    [property: JsonPropertyName("antibiotico")] AntibioticTest Antibiotic,
    [property: JsonPropertyName("litros")] int Liters,
    [property: JsonPropertyName("kg")] decimal Kg,
    [property: JsonPropertyName("valor_cop")] long ValueCop,
    [property: JsonPropertyName("medicion_fin")] DateTimeOffset MeasurementEnd,
    [property: JsonPropertyName("registrada_en")] DateTimeOffset RecordedAt,
    [property: JsonPropertyName("recibida_en")] DateTimeOffset ReceivedAt)
{
    public static CollectionResponse From(MilkCollection c) => new(
        c.Id.ToString(), c.TripId, c.Tank, c.Farm, new FarmerResponse(c.MaskedFarmerId),
        c.Status, c.Reason, c.HeightCm, c.TemperatureC, c.Antibiotic, c.Liters,
        Measurements.GramsToKg(c.Grams), c.ValueCop, c.MeasurementEnd, c.RecordedAt, c.ReceivedAt);
}

public sealed record TripLoadResponse(
    [property: JsonPropertyName("viaje")] string Trip,
    [property: JsonPropertyName("placa")] string Plate,
    [property: JsonPropertyName("litros")] long Liters,
    [property: JsonPropertyName("kg")] decimal Kg,
    [property: JsonPropertyName("capacidad_l")] int CapacityLiters,
    [property: JsonPropertyName("carga_util_kg")] decimal PayloadKg,
    [property: JsonPropertyName("restante_l")] int RemainingLiters,
    [property: JsonPropertyName("restante_kg")] decimal RemainingKg)
{
    public static TripLoadResponse From(TripView v) => new(
        v.Trip.Id, v.Trip.Plate, v.Load.Liters, v.Load.Kg, v.Load.CapacityLiters,
        v.Load.PayloadKg, v.Load.RemainingLiters, v.Load.RemainingKg);
}

public sealed record CollectionPageResponse(
    [property: JsonPropertyName("carga")] TripLoadResponse Load,
    [property: JsonPropertyName("items")] IReadOnlyList<CollectionResponse> Items,
    [property: JsonPropertyName("pagina")] int Page,
    [property: JsonPropertyName("tamano")] int PageSize,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("calculado_en")] DateTimeOffset CalculatedAt);

public sealed record FieldErrorResponse(
    [property: JsonPropertyName("campo")] string Field,
    [property: JsonPropertyName("mensaje")] string Message);

public sealed record ErrorsResponse(
    [property: JsonPropertyName("errores")] IReadOnlyList<FieldErrorResponse> Errors)
{
    public static ErrorsResponse From(IEnumerable<FieldError> errors) =>
        new(errors.Select(e => new FieldErrorResponse(e.Field, e.Message)).ToList());
}

public sealed record DoesNotFitResponse(
    [property: JsonPropertyName("motivo")] string Reason,
    [property: JsonPropertyName("restante_l")] int RemainingLiters);
