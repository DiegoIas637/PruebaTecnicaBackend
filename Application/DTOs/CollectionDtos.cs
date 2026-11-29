using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Application.DTOs;

public sealed class RegisterCollectionRequest
{
    [JsonPropertyName("tanque")]
    [Description("Código del tanque de la ruta del viaje, por ejemplo T-0412.")]
    public string? Tank { get; set; }

    [JsonPropertyName("altura_cm")]
    [Description("Lectura de la varilla en cm: mayor que 0, un decimal, hasta la altura máxima del tanque.")]
    public decimal? HeightCm { get; set; }

    [JsonPropertyName("temperatura_c")]
    [Description("Temperatura en °C, de -5.0 a 40.0, un decimal.")]
    public decimal? TemperatureC { get; set; }

    [JsonPropertyName("antibiotico")]
    [Description("NEGATIVO | POSITIVO")]
    public string? Antibiotic { get; set; }

    [JsonPropertyName("medicion_fin")]
    [Description("Hora en que terminó de medir, ISO 8601 con desfase. No futura.")]
    public DateTimeOffset? MeasurementEnd { get; set; }

    [JsonPropertyName("registrada_en")]
    [Description("Hora de la tablet al confirmar el registro, ISO 8601 con desfase. No futura.")]
    public DateTimeOffset? RecordedAt { get; set; }
}

public sealed record ListCollectionsQuery(string? Status, int? Page, int? PageSize);

public sealed record FarmerResponse(
    [property: JsonPropertyName("cedula_enmascarada")] string MaskedId);

public sealed record CollectionResponse(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("viaje")] string Trip,
    [property: JsonPropertyName("tanque")] string Tank,
    [property: JsonPropertyName("finca")] string Farm,
    [property: JsonPropertyName("ganadero")] FarmerResponse Farmer,
    [property: JsonPropertyName("estado"), Description("RECOLECTADA | NO_RECOLECTADA")] string Status,
    [property: JsonPropertyName("motivo"), Description("null | ALTURA_MINIMA | ANTIBIOTICO | TEMPERATURA")] string? Reason,
    [property: JsonPropertyName("altura_cm")] decimal HeightCm,
    [property: JsonPropertyName("temperatura_c")] decimal TemperatureC,
    [property: JsonPropertyName("antibiotico"), Description("NEGATIVO | POSITIVO")] string Antibiotic,
    [property: JsonPropertyName("litros")] int Liters,
    [property: JsonPropertyName("kg")] decimal Kg,
    [property: JsonPropertyName("valor_cop")] long ValueCop,
    [property: JsonPropertyName("medicion_fin")] DateTimeOffset MeasurementEnd,
    [property: JsonPropertyName("registrada_en")] DateTimeOffset RecordedAt,
    [property: JsonPropertyName("recibida_en")] DateTimeOffset ReceivedAt);

public sealed record TripLoadResponse(
    [property: JsonPropertyName("viaje")] string Trip,
    [property: JsonPropertyName("placa")] string Plate,
    [property: JsonPropertyName("litros")] long Liters,
    [property: JsonPropertyName("kg")] decimal Kg,
    [property: JsonPropertyName("capacidad_l")] int CapacityLiters,
    [property: JsonPropertyName("carga_util_kg")] decimal PayloadKg,
    [property: JsonPropertyName("restante_l")] int RemainingLiters,
    [property: JsonPropertyName("restante_kg")] decimal RemainingKg);

public sealed record CollectionPageResponse(
    [property: JsonPropertyName("carga")] TripLoadResponse Load,
    [property: JsonPropertyName("items")] IReadOnlyList<CollectionResponse> Items,
    [property: JsonPropertyName("pagina")] int Page,
    [property: JsonPropertyName("tamano")] int PageSize,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("calculado_en")] DateTimeOffset CalculatedAt);

public sealed record RegisterCollectionResult(CollectionResponse Collection, bool IsReplay);
