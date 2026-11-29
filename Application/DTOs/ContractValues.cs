using Domain.Models;

namespace Application.DTOs;

public static class ContractValues
{
    private static readonly Dictionary<AntibioticTest, string> Antibiotics = new()
    {
        [AntibioticTest.Negative] = "NEGATIVO",
        [AntibioticTest.Positive] = "POSITIVO",
    };

    private static readonly Dictionary<CollectionStatus, string> Statuses = new()
    {
        [CollectionStatus.Collected] = "RECOLECTADA",
        [CollectionStatus.NotCollected] = "NO_RECOLECTADA",
    };

    private static readonly Dictionary<RejectionReason, string> Reasons = new()
    {
        [RejectionReason.MinimumHeight] = "ALTURA_MINIMA",
        [RejectionReason.Antibiotic] = "ANTIBIOTICO",
        [RejectionReason.Temperature] = "TEMPERATURA",
    };

    public const string DoesNotFit = "NO_CABE";

    public static string Of(AntibioticTest value) => Antibiotics[value];

    public static string Of(CollectionStatus value) => Statuses[value];

    public static string? Of(RejectionReason? value) => value is { } v ? Reasons[v] : null;

    public static bool TryParseAntibiotic(string? value, out AntibioticTest result) => TryParse(Antibiotics, value, out result);

    public static bool TryParseStatus(string? value, out CollectionStatus result) => TryParse(Statuses, value, out result);

    private static bool TryParse<T>(Dictionary<T, string> map, string? value, out T result) where T : struct
    {
        foreach (var (key, name) in map)
        {
            if (string.Equals(name, value, StringComparison.Ordinal))
            {
                result = key;
                return true;
            }
        }
        result = default;
        return false;
    }
}
