namespace PruebaTecnicaBackend.Application.Configuration;

public sealed class BusinessRulesOptions
{
    public const string Section = "BusinessRules";

    public int MeasurementValidityMinutes { get; set; } = 20;

    public int ClockToleranceSeconds { get; set; } = 0;

    public int MaxPageSize { get; set; } = 50;

    public decimal MinTemperatureC { get; set; } = -5.0m;

    public decimal MaxTemperatureC { get; set; } = 40.0m;
}
