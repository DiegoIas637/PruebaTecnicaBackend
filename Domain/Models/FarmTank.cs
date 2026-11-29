namespace Domain.Models;

public sealed record FarmTank(string Code, string Route, string Farm, string FarmerId, CalibrationTable Calibration)
{
    public string MaskedFarmerId =>
        "XXXX" + (FarmerId.Length <= 4 ? FarmerId : FarmerId[^4..]);
}
