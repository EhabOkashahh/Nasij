namespace NasijGradProject.Domain.Entities;

/// <summary>A customer order that groups factory quotations.</summary>
public class Order : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public decimal Price { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }

    public ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();
}
