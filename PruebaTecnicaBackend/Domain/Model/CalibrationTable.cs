namespace PruebaTecnicaBackend.Domain.Model;

public sealed class CalibrationTable
{
    private readonly (int HeightTenths, int Liters)[] _rows;

    public CalibrationTable(IEnumerable<(decimal HeightCm, int Liters)> rows)
    {
        _rows = rows.Select(r => (Measurements.ToTenths(r.HeightCm), r.Liters)).ToArray();
        if (_rows.Length < 2)
            throw new ArgumentException("A calibration table needs at least two rows.", nameof(rows));
        for (var i = 1; i < _rows.Length; i++)
        {
            if (_rows[i].HeightTenths <= _rows[i - 1].HeightTenths)
                throw new ArgumentException("Calibration heights must be strictly increasing.", nameof(rows));
            if (_rows[i].Liters < _rows[i - 1].Liters)
                throw new ArgumentException("Calibration liters must not decrease.", nameof(rows));
        }
    }

    public decimal MinimumHeightCm => _rows[0].HeightTenths / 10m;

    public decimal MaximumHeightCm => _rows[^1].HeightTenths / 10m;

    public bool IsBelowAgitator(decimal heightCm) => heightCm < MinimumHeightCm;

    public bool ExceedsMaximumHeight(decimal heightCm) => heightCm > MaximumHeightCm;

    public int LitersAt(decimal heightCm)
    {
        var h = Measurements.ToTenths(heightCm);
        if (h < _rows[0].HeightTenths || h > _rows[^1].HeightTenths)
            throw new ArgumentOutOfRangeException(nameof(heightCm), "The height is outside the calibration table.");

        for (var i = 0; i < _rows.Length - 1; i++)
        {
            var (h0, l0) = _rows[i];
            var (h1, l1) = _rows[i + 1];
            if (h > h1)
                continue;
            if (h == h0)
                return l0;

            long numerator = (long)(h - h0) * (l1 - l0);
            long denominator = h1 - h0;
            return l0 + (int)((2 * numerator + denominator) / (2 * denominator));
        }

        return _rows[^1].Liters;
    }
}
