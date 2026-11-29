using PruebaTecnicaBackend.Application.Configuration;
using PruebaTecnicaBackend.Application.Ports.Inbound;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Application.UseCases;

internal static class RegistrationValidator
{
    public static List<FieldError> Validate(RegisterCollectionCommand c, DateTimeOffset now, BusinessRulesOptions rules)
    {
        var errors = new List<FieldError>();
        var futureLimit = now.AddSeconds(rules.ClockToleranceSeconds);

        if (string.IsNullOrWhiteSpace(c.Tank))
            errors.Add(new(ContractFields.Tank, "El tanque es obligatorio."));

        if (c.HeightCm is null)
            errors.Add(new(ContractFields.HeightCm, "La altura es obligatoria."));
        else if (c.HeightCm <= 0)
            errors.Add(new(ContractFields.HeightCm, "La altura debe ser mayor que 0."));
        else if (!Measurements.HasAtMostOneDecimal(c.HeightCm.Value))
            errors.Add(new(ContractFields.HeightCm, "La altura admite un solo decimal."));

        if (c.TemperatureC is null)
            errors.Add(new(ContractFields.TemperatureC, "La temperatura es obligatoria."));
        else if (c.TemperatureC < rules.MinTemperatureC || c.TemperatureC > rules.MaxTemperatureC)
            errors.Add(new(ContractFields.TemperatureC,
                $"La temperatura debe estar entre {rules.MinTemperatureC:0.0} y {rules.MaxTemperatureC:0.0} °C."));
        else if (!Measurements.HasAtMostOneDecimal(c.TemperatureC.Value))
            errors.Add(new(ContractFields.TemperatureC, "La temperatura admite un solo decimal."));

        if (c.Antibiotic is null)
            errors.Add(new(ContractFields.Antibiotic, "Indique el resultado de la prueba: NEGATIVO o POSITIVO."));

        var endIsValid = false;
        if (c.MeasurementEnd is null)
            errors.Add(new(ContractFields.MeasurementEnd, "La hora de fin de la medición es obligatoria."));
        else if (c.MeasurementEnd > futureLimit)
            errors.Add(new(ContractFields.MeasurementEnd, "La hora de fin de la medición no puede ser futura."));
        else
            endIsValid = true;

        var recordedIsValid = false;
        if (c.RecordedAt is null)
            errors.Add(new(ContractFields.RecordedAt, "La hora de registro es obligatoria."));
        else if (c.RecordedAt > futureLimit)
            errors.Add(new(ContractFields.RecordedAt, "La hora de registro no puede ser futura."));
        else
            recordedIsValid = true;

        if (endIsValid && recordedIsValid)
        {
            var elapsed = c.RecordedAt!.Value - c.MeasurementEnd!.Value;
            if (elapsed < TimeSpan.Zero)
                errors.Add(new(ContractFields.MeasurementEnd, "La medición no puede terminar después de confirmar el registro."));
            else if (elapsed > TimeSpan.FromMinutes(rules.MeasurementValidityMinutes))
                errors.Add(new(ContractFields.MeasurementEnd,
                    $"Pasaron más de {rules.MeasurementValidityMinutes} minutos desde que terminó la medición. Mida de nuevo."));
        }

        return errors;
    }
}
