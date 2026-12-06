namespace NasijGradProject.Domain.Entities;

/// <summary>A portfolio showcase item published by a designer.</summary>
public class PortfolioItem : BaseEntity
{
    public Guid DesignerId { get; set; }
    public Designer Designer { get; set; } = null!;

    /// <summary>Human-readable item number (the ERD treats this as the natural key).</summary>
    public string ItemNumber { get; set; } = null!;

    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? FilePath { get; set; }
}
