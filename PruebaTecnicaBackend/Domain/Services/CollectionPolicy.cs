using PruebaTecnicaBackend.Domain.Model;

namespace PruebaTecnicaBackend.Domain.Services;

public sealed record EvaluationResult(
    CollectionStatus Status,
    RejectionReason? Reason,
    int Liters,
    long Grams,
    long ValueCop)
{
    public static EvaluationResult Rejected(RejectionReason reason) =>
        new(CollectionStatus.NotCollected, reason, 0, 0, 0);
}

public static class CollectionPolicy
{
    public static EvaluationResult Evaluate(
        CalibrationTable calibration,
        MilkType milk,
        decimal heightCm,
        decimal temperatureC,
        AntibioticTest antibiotic)
    {
        if (calibration.IsBelowAgitator(heightCm))
            return EvaluationResult.Rejected(RejectionReason.MinimumHeight);
        if (antibiotic == AntibioticTest.Positive)
            return EvaluationResult.Rejected(RejectionReason.Antibiotic);
        if (temperatureC > milk.MaxAcceptedTemperatureC)
            return EvaluationResult.Rejected(RejectionReason.Temperature);

        var liters = calibration.LitersAt(heightCm);
        return new EvaluationResult(
            CollectionStatus.Collected,
            null,
            liters,
            milk.Grams(liters),
            milk.ValueCop(liters, temperatureC));
    }
}
