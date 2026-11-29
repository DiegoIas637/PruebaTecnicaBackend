using System.Text.Json.Serialization;

namespace Application.DTOs;

public sealed record FieldError(
    [property: JsonPropertyName("campo")] string Field,
    [property: JsonPropertyName("mensaje")] string Message);

public sealed record ErrorsResponse(
    [property: JsonPropertyName("errores")] IReadOnlyList<FieldError> Errors);

public sealed record DoesNotFitResponse(
    [property: JsonPropertyName("motivo")] string Reason,
    [property: JsonPropertyName("restante_l")] int RemainingLiters);

public sealed record MessageResponse(
    [property: JsonPropertyName("mensaje")] string Message);

public static class ContractFields
{
    public const string Tank = "tanque";
    public const string HeightCm = "altura_cm";
    public const string TemperatureC = "temperatura_c";
    public const string Antibiotic = "antibiotico";
    public const string MeasurementEnd = "medicion_fin";
    public const string RecordedAt = "registrada_en";
    public const string Status = "estado";
    public const string Page = "pagina";
    public const string PageSize = "tamano";
    public const string Username = "usuario";
    public const string Password = "contrasena";
}
