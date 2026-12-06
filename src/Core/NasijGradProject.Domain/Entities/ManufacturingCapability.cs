namespace NasijGradProject.Domain.Entities;

/// <summary>A production capability advertised by a factory.</summary>
public class ManufacturingCapability : BaseEntity
{
    public Guid FactoryId { get; set; }
    public Factory Factory { get; set; } = null!;

    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
