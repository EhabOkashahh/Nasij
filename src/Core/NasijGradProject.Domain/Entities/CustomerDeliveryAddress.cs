namespace NasijGradProject.Domain.Entities;

/// <summary>
/// Default delivery address for a customer. Created by the (previously uncommitted)
/// AddCustomerDefaultDeliveryAddress migration and kept as a supporting entity.
/// </summary>
public class CustomerDeliveryAddress : BaseEntity
{
    public Guid CustomerUserId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string RecipientName { get; set; } = null!;
    public string Line1 { get; set; } = null!;
    public string? Line2 { get; set; }
    public string City { get; set; } = null!;
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public string CountryCode { get; set; } = null!;
    public bool IsDefault { get; set; }
}
