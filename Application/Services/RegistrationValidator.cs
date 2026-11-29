using Application.Configurations;
using Application.DTOs;
using Domain.Models;

namespace Application.Services;

public sealed record ValidRegistration(
    string Tank,
    decimal HeightCm,
    decimal TemperatureC,
    AntibioticTest Antibiotic,
    DateTimeOffset MeasurementEnd,
    DateTimeOffset RecordedAt);

public static class RegistrationValidator
{
    public static ValidRegistration? Validate(
        RegisterCollectionRequest r, DateTimeOffset now, BusinessRulesOptions rules, out List<FieldError> errors)
    {
        errors = [];
        var futureLimit = now.AddSeconds(rules.ClockToleranceSeconds);

        if (string.IsNullOrWhiteSpace(r.Tank))
            errors.Add(new(ContractFields.Tank, "El tanque es obligatorio."));

        if (r.HeightCm is null)
            errors.Add(new(ContractFields.HeightCm, "La altura es obligatoria."));
        else if (r.HeightCm <= 0)
            errors.Add(new(ContractFields.HeightCm, "La altura debe ser mayor que 0."));
        else if (!Measurements.HasAtMostOneDecimal(r.HeightCm.Value))
            errors.Add(new(ContractFields.HeightCm, "La altura admite un solo decimal."));

        if (r.TemperatureC is null)
            errors.Add(new(ContractFields.TemperatureC, "La temperatura es obligatoria."));
        else if (r.TemperatureC < rules.MinTemperatureC || r.TemperatureC > rules.MaxTemperatureC)
            errors.Add(new(ContractFields.TemperatureC,
                $"La temperatura debe estar entre {rules.MinTemperatureC:0.0} y {rules.MaxTemperatureC:0.0} °C."));
        else if (!Measurements.HasAtMostOneDecimal(r.TemperatureC.Value))
            errors.Add(new(ContractFields.TemperatureC, "La temperatura admite un solo decimal."));

        if (!ContractValues.TryParseAntibiotic(r.Antibiotic, out var antibiotic))
            errors.Add(new(ContractFields.Antibiotic, "Indique el resultado de la prueba: NEGATIVO o POSITIVO."));

        var endIsValid = false;
        if (r.MeasurementEnd is null)
            errors.Add(new(ContractFields.MeasurementEnd, "La hora de fin de la medición es obligatoria."));
        else if (r.MeasurementEnd > futureLimit)
            errors.Add(new(ContractFields.MeasurementEnd, "La hora de fin de la medición no puede ser futura."));
        else
            endIsValid = true;

        var recordedIsValid = false;
        if (r.RecordedAt is null)
            errors.Add(new(ContractFields.RecordedAt, "La hora de registro es obligatoria."));
        else if (r.RecordedAt > futureLimit)
            errors.Add(new(ContractFields.RecordedAt, "La hora de registro no puede ser futura."));
        else
            recordedIsValid = true;

        if (endIsValid && recordedIsValid)
        {
            var elapsed = r.RecordedAt!.Value - r.MeasurementEnd!.Value;
            if (elapsed < TimeSpan.Zero)
                errors.Add(new(ContractFields.MeasurementEnd, "La medición no puede terminar después de confirmar el registro."));
            else if (elapsed > TimeSpan.FromMinutes(rules.MeasurementValidityMinutes))
                errors.Add(new(ContractFields.MeasurementEnd,
                    $"Pasaron más de {rules.MeasurementValidityMinutes} minutos desde que terminó la medición. Mida de nuevo."));
        }

        if (errors.Count > 0)
            return null;

        return new ValidRegistration(
            r.Tank!.Trim().ToUpperInvariant(), r.HeightCm!.Value, r.TemperatureC!.Value, antibiotic,
            ToWholeSeconds(r.MeasurementEnd!.Value), ToWholeSeconds(r.RecordedAt!.Value));
    }

    private static DateTimeOffset ToWholeSeconds(DateTimeOffset value) =>
        new(value.Ticks - value.Ticks % TimeSpan.TicksPerSecond, value.Offset);
}
