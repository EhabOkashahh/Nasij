namespace NasijGradProject.Domain.Entities;

public class Factory : UserAccount
{
    /// <summary>Stored in the ERD as "Name"; the API keeps the FactoryName name.</summary>
    public string FactoryName { get; set; } = null!;

    public string Country { get; set; } = null!;
    public string City { get; set; } = null!;
    public string? Address { get; set; }
    public int ProductionCapacityPerMonth { get; set; }

    /// <summary>Free-form location derived from country/city/address for the ERD field.</summary>
    public string? Location { get; set; }

    /// <summary>Public contact details for the factory (email, phone, ...).</summary>
    public string? ContactInformation { get; set; }

    public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
    public ICollection<ManufacturingCapability> ManufacturingCapabilities { get; set; } = new List<ManufacturingCapability>();
}
