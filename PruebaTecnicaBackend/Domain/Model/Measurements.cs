namespace PruebaTecnicaBackend.Domain.Model;

public static class Measurements
{
    public static bool HasAtMostOneDecimal(decimal value)
    {
        var timesTen = value * 10m;
        return timesTen == decimal.Truncate(timesTen);
    }

    public static int ToTenths(decimal value)
    {
        if (!HasAtMostOneDecimal(value))
            throw new ArgumentException("The value must have at most one decimal place.", nameof(value));
        return (int)(value * 10m);
    }

    public static decimal GramsToKg(long grams)
    {
        if (grams < 0)
            grams = 0;
        return ((grams + 50) / 100) / 10m;
    }
}
