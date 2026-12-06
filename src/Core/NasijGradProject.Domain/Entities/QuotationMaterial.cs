namespace NasijGradProject.Domain.Entities;

/// <summary>Join table linking a quotation to the materials it prices.</summary>
public class QuotationMaterial
{
    public Guid QuotationId { get; set; }
    public Quotation Quotation { get; set; } = null!;

    public Guid MaterialId { get; set; }
    public Material Material { get; set; } = null!;
}
