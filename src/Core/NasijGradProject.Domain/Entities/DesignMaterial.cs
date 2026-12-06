namespace NasijGradProject.Domain.Entities;

/// <summary>Join table linking a design to the materials it consumes.</summary>
public class DesignMaterial
{
    public Guid DesignId { get; set; }
    public Design Design { get; set; } = null!;

    public Guid MaterialId { get; set; }
    public Material Material { get; set; } = null!;
}
