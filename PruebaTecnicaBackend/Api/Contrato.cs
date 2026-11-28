using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PruebaTecnicaBackend.Application;
using PruebaTecnicaBackend.Domain;

namespace PruebaTecnicaBackend.Api;

/// <summary>Cuerpo del POST. Todo es nullable a propósito: un campo ausente es un error de campo (400), no un fallo de binding.</summary>
public sealed class RegistrarRecoleccionSolicitud
{
    public string? Tanque { get; set; }
    public decimal? AlturaCm { get; set; }
    public decimal? TemperaturaC { get; set; }
    public Antibiotico? Antibiotico { get; set; }
    public DateTimeOffset? MedicionFin { get; set; }
    public DateTimeOffset? RegistradaEn { get; set; }
}

public sealed record GanaderoDto(string CedulaEnmascarada);

public sealed record RecoleccionDto(
    string Id,
    string Viaje,
    string Tanque,
    string Finca,
    GanaderoDto Ganadero,
    EstadoRecoleccion Estado,
    MotivoNoRecoleccion? Motivo,
    decimal AlturaCm,
    decimal TemperaturaC,
    Antibiotico Antibiotico,
    int Litros,
    decimal Kg,
    long ValorCop,
    DateTimeOffset MedicionFin,
    DateTimeOffset RegistradaEn,
    DateTimeOffset RecibidaEn)
{
    public static RecoleccionDto De(Recoleccion r) => new(
        r.Id.ToString(), r.ViajeId, r.Tanque, r.Finca, new GanaderoDto(r.CedulaEnmascarada),
        r.Estado, r.Motivo, r.AlturaCm, r.TemperaturaC, r.Antibiotico, r.Litros,
        Medidas.GramosAKg(r.Gramos), r.ValorCop, r.MedicionFin, r.RegistradaEn, r.RecibidaEn);
}

public sealed record CargaDto(
    string Viaje,
    string Placa,
    long Litros,
    decimal Kg,
    int CapacidadL,
    decimal CargaUtilKg,
    int RestanteL,
    decimal RestanteKg)
{
    public static CargaDto De(VistaViaje v) => new(
        v.Viaje.Id, v.Viaje.Placa, v.Carga.Litros, v.Carga.Kg, v.Carga.CapacidadLitros,
        v.Carga.CargaUtilKg, v.Carga.RestanteLitros, v.Carga.RestanteKg);
}

public sealed record PaginaDto(CargaDto Carga, IReadOnlyList<RecoleccionDto> Items, int Pagina, int Tamano, int Total, DateTimeOffset CalculadoEn);

public sealed record ErroresDto(IReadOnlyList<ErrorCampo> Errores);

public sealed record NoCabeDto(string Motivo, int RestanteL);

/// <summary>
/// Instantes en ISO 8601 con desfase explícito. Al leer exige el desfase (Z o ±hh:mm): una hora sin zona es ambigua
/// y el servidor no debe adivinar. Al escribir usa la hora de Colombia (UTC-5, sin horario de verano).
/// </summary>
public sealed partial class InstanteColombiaConverter : JsonConverter<DateTimeOffset>
{
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex ConDesfase();

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var texto = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (texto is null || !ConDesfase().IsMatch(texto)
            || !DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out var valor))
            throw new JsonException("Instante inválido: se espera ISO 8601 con desfase.");
        return valor;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToOffset(Colombia).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture));
}
