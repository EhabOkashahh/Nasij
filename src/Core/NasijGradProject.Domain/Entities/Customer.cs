using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

public class Customer : UserAccount
{
    /// <summary>Stored in the ERD as "Type"; the API keeps the CustomerType name.</summary>
    public CustomerType CustomerType { get; set; }

    public string? Preferences { get; set; }

    /// <summary>Delivery city captured during registration (legacy profile column).</summary>
    public string? City { get; set; }

    /// <summary>Delivery country captured during registration (legacy profile column).</summary>
    public string? Country { get; set; }

    public CustomerDeliveryAddress? DeliveryAddress { get; set; }

    public ICollection<Measurement> Measurements { get; set; } = new List<Measurement>();
    public ICollection<DesignRequest> DesignRequests { get; set; } = new List<DesignRequest>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
