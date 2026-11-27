namespace NasijGradProject.Domain.Entities;

public class Factory : UserAccount
{
    public string FactoryName { get; set; } = null!;
    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? Address { get; set; }
    public int ProductionCapacityPerMonth { get; set; }
}
