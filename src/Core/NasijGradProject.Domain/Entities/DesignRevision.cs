namespace NasijGradProject.Domain.Entities;

/// <summary>
/// Immutable-ish snapshot of a design. <see cref="SpecJson"/> stores the complete
/// <c>GarmentSpec</c> round-trip state as Postgres <c>jsonb</c>.
/// </summary>
public class DesignRevision : BaseEntity
{
    public Guid DesignId { get; set; }
    public Design Design { get; set; } = null!;

    public int RevisionNumber { get; set; }
    public string SpecJson { get; set; } = "{}";

    public string? Notes { get; set; }
    public string? Instruction { get; set; }
    public string? EngineUsed { get; set; }

    public string? FrontPngUrl { get; set; }
    public string? FrontSvgUrl { get; set; }
    public string? BackPngUrl { get; set; }
    public string? BackSvgUrl { get; set; }
    public string? FrontEditorialFlatUrl { get; set; }
    public string? BackEditorialFlatUrl { get; set; }

    public ICollection<TechPack> TechPacks { get; set; } = new List<TechPack>();
    public ICollection<FabricEstimate> FabricEstimates { get; set; } = new List<FabricEstimate>();
}
