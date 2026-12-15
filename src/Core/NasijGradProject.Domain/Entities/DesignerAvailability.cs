namespace NasijGradProject.Domain.Entities;

/// <summary>Whether a designer currently accepts work for a garment. Catalog keys resolve against this.</summary>
public class DesignerAvailability : BaseEntity
{
    public Guid DesignerId { get; set; }
    public string Garment { get; set; } = null!;
    public bool IsAvailable { get; set; } = true;
}
