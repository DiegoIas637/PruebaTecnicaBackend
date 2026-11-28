using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Application;

/// <summary>Validaciones del cuerpo del POST que no dependen del tanque. Devuelve todos los errores, no solo el primero.</summary>
internal static class ValidadorRegistro
{
    public static List<ErrorCampo> Validar(RegistrarRecoleccionComando c, DateTimeOffset ahora, ReglasOptions reglas)
    {
        var errores = new List<ErrorCampo>();
        var limiteFuturo = ahora.AddSeconds(reglas.ToleranciaRelojSegundos);

        if (string.IsNullOrWhiteSpace(c.Tanque))
            errores.Add(new("tanque", "El tanque es obligatorio."));

        if (c.AlturaCm is null)
            errores.Add(new("altura_cm", "La altura es obligatoria."));
        else if (c.AlturaCm <= 0)
            errores.Add(new("altura_cm", "La altura debe ser mayor que 0."));
        else if (!Medidas.TieneMaximoUnDecimal(c.AlturaCm.Value))
            errores.Add(new("altura_cm", "La altura admite un solo decimal."));

        if (c.TemperaturaC is null)
            errores.Add(new("temperatura_c", "La temperatura es obligatoria."));
        else if (c.TemperaturaC < reglas.TemperaturaMinimaC || c.TemperaturaC > reglas.TemperaturaMaximaC)
            errores.Add(new("temperatura_c", $"La temperatura debe estar entre {reglas.TemperaturaMinimaC:0.0} y {reglas.TemperaturaMaximaC:0.0} °C."));
        else if (!Medidas.TieneMaximoUnDecimal(c.TemperaturaC.Value))
            errores.Add(new("temperatura_c", "La temperatura admite un solo decimal."));

        if (c.Antibiotico is null)
            errores.Add(new("antibiotico", "Indique el resultado de la prueba: NEGATIVO o POSITIVO."));

        var finOk = false;
        if (c.MedicionFin is null)
            errores.Add(new("medicion_fin", "La hora de fin de la medición es obligatoria."));
        else if (c.MedicionFin > limiteFuturo)
            errores.Add(new("medicion_fin", "La hora de fin de la medición no puede ser futura."));
        else
            finOk = true;

        var registroOk = false;
        if (c.RegistradaEn is null)
            errores.Add(new("registrada_en", "La hora de registro es obligatoria."));
        else if (c.RegistradaEn > limiteFuturo)
            errores.Add(new("registrada_en", "La hora de registro no puede ser futura."));
        else
            registroOk = true;

        if (finOk && registroOk)
        {
            // La vigencia se mide contra la hora en que la tablet confirmó el registro, no contra la hora de llegada
            // al servidor: un envío sin señal puede llegar horas después y la medición sigue siendo válida.
            var transcurrido = c.RegistradaEn!.Value - c.MedicionFin!.Value;
            if (transcurrido < TimeSpan.Zero)
                errores.Add(new("medicion_fin", "La medición no puede terminar después de confirmar el registro."));
            else if (transcurrido > TimeSpan.FromMinutes(reglas.VigenciaMedicionMinutos))
                errores.Add(new("medicion_fin", $"Pasaron más de {reglas.VigenciaMedicionMinutos} minutos desde que terminó la medición. Mida de nuevo."));
        }

        return errores;
    }
}
