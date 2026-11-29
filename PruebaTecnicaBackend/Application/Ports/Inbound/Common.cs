namespace PruebaTecnicaBackend.Application.Ports.Inbound;

public sealed record SessionUser(string Name, string Role, string Route);

public static class Roles
{
    public const string Collector = "RECOLECTOR";
    public const string StorageCoordinator = "COORDINADOR_ACOPIO";
}

public sealed record FieldError(string Field, string Message);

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
}
