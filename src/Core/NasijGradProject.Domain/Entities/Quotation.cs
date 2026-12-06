using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A factory quotation for an order, priced from its required materials.</summary>
public class Quotation : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid FactoryId { get; set; }
    public Factory Factory { get; set; } = null!;

    public int Quantity { get; set; }
    public QuotationStatus Status { get; set; } = QuotationStatus.Draft;
    public decimal Price { get; set; }

    /// <summary>Production lead time in days.</summary>
    public int LeadTime { get; set; }

    public DateTime? EstimatedDeliveryDate { get; set; }

    public ICollection<QuotationMaterial> Materials { get; set; } = new List<QuotationMaterial>();
}
