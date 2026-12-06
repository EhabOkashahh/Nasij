using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A raw material or trim used to build designs and cost quotations.</summary>
public class Material : BaseEntity
{
    public string Name { get; set; } = null!;
    public string? Composition { get; set; }
    public decimal Cost { get; set; }
    public string? Color { get; set; }
    public string? Supplier { get; set; }
    public MaterialAvailability Availability { get; set; } = MaterialAvailability.InStock;
    public string? PhysicalProperties { get; set; }

    public ICollection<DesignMaterial> DesignMaterials { get; set; } = new List<DesignMaterial>();
    public ICollection<QuotationMaterial> QuotationMaterials { get; set; } = new List<QuotationMaterial>();
}
