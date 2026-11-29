using PruebaTecnicaBackend.Domain.Model;
using PruebaTecnicaBackend.Domain.Services;

namespace PruebaTecnicaBackend.Tests;

public class CalibrationTableTests
{
    private static readonly CalibrationTable T0412 = new(
    [
        (15m, 98), (25m, 205), (35m, 328), (45m, 461), (55m, 599),
        (65m, 737), (75m, 870), (85m, 993), (95m, 1099), (105m, 1178),
    ]);

    [Theory]
    [InlineData(15.0, 98)]
    [InlineData(25.0, 205)]
    [InlineData(105.0, 1178)]
    [InlineData(20.9, 161)]
    [InlineData(20.0, 152)]
    [InlineData(15.1, 99)]
    [InlineData(104.9, 1177)]
    public void Interpolates_linearly_and_rounds_half_up(double height, int expectedLiters) =>
        Assert.Equal(expectedLiters, T0412.LitersAt((decimal)height));

    [Theory]
    [InlineData(14.9)]
    [InlineData(105.1)]
    public void Rejects_heights_outside_the_table(double height) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => T0412.LitersAt((decimal)height));

    [Fact]
    public void Rejects_heights_with_more_than_one_decimal() =>
        Assert.Throws<ArgumentException>(() => T0412.LitersAt(20.95m));

    [Fact]
    public void Rounds_exact_half_up_and_below_half_down()
    {
        var table = new CalibrationTable([(10m, 0), (20m, 1)]);
        Assert.Equal(1, table.LitersAt(15.0m));
        Assert.Equal(0, table.LitersAt(14.9m));
    }

    [Fact]
    public void Exposes_agitator_level_and_maximum_height()
    {
        Assert.Equal(15m, T0412.MinimumHeightCm);
        Assert.Equal(105m, T0412.MaximumHeightCm);
        Assert.True(T0412.IsBelowAgitator(14.9m));
        Assert.False(T0412.IsBelowAgitator(15.0m));
        Assert.True(T0412.ExceedsMaximumHeight(105.1m));
        Assert.False(T0412.ExceedsMaximumHeight(105.0m));
    }

    [Fact]
    public void Rejects_malformed_tables()
    {
        Assert.Throws<ArgumentException>(() => new CalibrationTable([(10m, 5)]));
        Assert.Throws<ArgumentException>(() => new CalibrationTable([(20m, 5), (10m, 9)]));
        Assert.Throws<ArgumentException>(() => new CalibrationTable([(10m, 9), (20m, 5)]));
    }
}

public class CollectionPolicyTests
{
    private static readonly CalibrationTable Calibration = new([(15m, 98), (25m, 205), (35m, 328)]);
    private static readonly MilkType Cow = new("VACA", 1032, 2180, 30, 4.0m, 6.0m);

    [Fact]
    public void Computes_liters_weight_and_value_with_cold_bonus()
    {
        var r = CollectionPolicy.Evaluate(Calibration, Cow, 20.9m, 3.8m, AntibioticTest.Negative);

        Assert.Equal(CollectionStatus.Collected, r.Status);
        Assert.Null(r.Reason);
        Assert.Equal(161, r.Liters);
        Assert.Equal(166_152, r.Grams);
        Assert.Equal(355_810, r.ValueCop);
        Assert.Equal(166.2m, Measurements.GramsToKg(r.Grams));
    }

    [Theory]
    [InlineData(4.0, 2210)]
    [InlineData(4.1, 2180)]
    [InlineData(6.0, 2180)]
    public void Cold_bonus_and_temperature_limit(double temperature, int copPerLiter)
    {
        var r = CollectionPolicy.Evaluate(Calibration, Cow, 15.0m, (decimal)temperature, AntibioticTest.Negative);
        Assert.Equal(CollectionStatus.Collected, r.Status);
        Assert.Equal(98L * copPerLiter, r.ValueCop);
    }

    [Fact]
    public void Temperature_above_limit_is_not_collected()
    {
        var r = CollectionPolicy.Evaluate(Calibration, Cow, 25.0m, 6.1m, AntibioticTest.Negative);
        Assert.Equal(CollectionStatus.NotCollected, r.Status);
        Assert.Equal(RejectionReason.Temperature, r.Reason);
        Assert.Equal((0, 0L, 0L), (r.Liters, r.Grams, r.ValueCop));
    }

    [Theory]
    [InlineData(12.0, 7.0, AntibioticTest.Positive, RejectionReason.MinimumHeight)]
    [InlineData(14.9, 3.0, AntibioticTest.Negative, RejectionReason.MinimumHeight)]
    [InlineData(25.0, 7.0, AntibioticTest.Positive, RejectionReason.Antibiotic)]
    [InlineData(25.0, 3.0, AntibioticTest.Positive, RejectionReason.Antibiotic)]
    public void First_matching_reason_in_glossary_order_wins(
        double height, double temperature, AntibioticTest antibiotic, RejectionReason expected)
    {
        var r = CollectionPolicy.Evaluate(Calibration, Cow, (decimal)height, (decimal)temperature, antibiotic);
        Assert.Equal(CollectionStatus.NotCollected, r.Status);
        Assert.Equal(expected, r.Reason);
    }

    [Fact]
    public void A_different_milk_type_changes_weight_and_price_without_touching_rules()
    {
        var goat = new MilkType("CABRA", 1030, 3000, 0, 4.0m, 6.0m);
        var r = CollectionPolicy.Evaluate(Calibration, goat, 15.0m, 3.0m, AntibioticTest.Negative);
        Assert.Equal(98L * 1030, r.Grams);
        Assert.Equal(98L * 3000, r.ValueCop);
    }
}

public class TripLoadTests
{
    private static TripLoad Ttr412(long liters) => new(liters, liters * 1032, 6000, 6_150_000, 1032);

    [Fact]
    public void Remaining_is_the_lower_of_capacity_and_weight()
    {
        var load = Ttr412(5861);
        Assert.Equal(98, load.RemainingLiters);
        Assert.Equal(6048.6m, load.Kg);
        Assert.Equal(101.4m, load.RemainingKg);
    }

    [Fact]
    public void Remaining_is_never_negative()
    {
        var load = Ttr412(5959);
        Assert.Equal(0, load.RemainingLiters);
        Assert.Equal(0.3m, load.RemainingKg);
    }

    [Theory]
    [InlineData(98, true)]
    [InlineData(99, false)]
    public void Fits_respects_payload_even_with_spare_capacity(int liters, bool expected) =>
        Assert.Equal(expected, Ttr412(5861).Fits(liters, liters * 1032L));

    [Fact]
    public void Fits_respects_capacity_when_payload_allows_more()
    {
        var load = new TripLoad(990, 990 * 1032, 1000, 2_000_000, 1032);
        Assert.True(load.Fits(10, 10 * 1032L));
        Assert.False(load.Fits(11, 11 * 1032L));
    }

    [Fact]
    public void Incident_R03_v1_accepted_610_liters_that_exceeded_payload()
    {
        var before = new TripLoad(19_370, 19_370 * 1032L, 20_000, 20_500_000, 1032);

        Assert.True(19_370 + 610 <= 20_000);
        Assert.False(before.Fits(610, 610 * 1032L));
        Assert.Equal(494, before.RemainingLiters);
        Assert.Equal(19_864, 20_500_000 / 1032);
    }
}
