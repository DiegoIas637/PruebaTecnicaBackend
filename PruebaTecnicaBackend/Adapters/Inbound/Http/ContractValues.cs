using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Adapters.Inbound.Http;

public static class ContractEnums
{
    private static readonly Dictionary<Enum, string> Names = new()
    {
        [AntibioticTest.Negative] = "NEGATIVO",
        [AntibioticTest.Positive] = "POSITIVO",
        [CollectionStatus.Collected] = "RECOLECTADA",
        [CollectionStatus.NotCollected] = "NO_RECOLECTADA",
        [RejectionReason.MinimumHeight] = "ALTURA_MINIMA",
        [RejectionReason.Antibiotic] = "ANTIBIOTICO",
        [RejectionReason.Temperature] = "TEMPERATURA",
    };

    public static bool Handles(Type type) => Names.Keys.Any(k => k.GetType() == type);

    public static string NameOf(Enum value) =>
        Names.TryGetValue(value, out var name) ? name : throw new InvalidOperationException($"Enum member '{value}' has no contract name.");

    public static IReadOnlyList<string> NamesOf(Type type) =>
        Enum.GetValues(type).Cast<Enum>().Select(NameOf).ToList();

    public static bool TryParse<TEnum>(string? value, out TEnum result) where TEnum : struct, Enum
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (string.Equals(NameOf(candidate), value, StringComparison.Ordinal))
            {
                result = candidate;
                return true;
            }
        }
        result = default;
        return false;
    }
}

public sealed class ContractEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String && ContractEnums.TryParse<TEnum>(reader.GetString(), out var value))
            return value;
        throw new JsonException($"Invalid value for {typeof(TEnum).Name}.");
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(ContractEnums.NameOf(value));
}

public sealed class ContractEnumConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum && ContractEnums.Handles(typeToConvert);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options) =>
        (JsonConverter)Activator.CreateInstance(typeof(ContractEnumConverter<>).MakeGenericType(typeToConvert))!;
}

public sealed partial class ColombiaInstantConverter : JsonConverter<DateTimeOffset>
{
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    [GeneratedRegex(@"(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex HasOffset();

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
        if (text is null || !HasOffset().IsMatch(text)
            || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
            throw new JsonException("Invalid instant: ISO 8601 with offset expected.");
        return value;
    }

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToOffset(Colombia).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture));
}
