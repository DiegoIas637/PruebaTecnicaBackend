namespace Domain.Models;

public sealed record TankerTruck(string Plate, int CapacityLiters, int PayloadKg)
{
    public long PayloadGrams => (long)PayloadKg * 1000;
}
