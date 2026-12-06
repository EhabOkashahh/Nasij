using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A review captured against a design (design, technical or commercial).</summary>
public class DesignReview : BaseEntity
{
    public Guid DesignId { get; set; }
    public Design Design { get; set; } = null!;

    public ReviewType ReviewType { get; set; }
    public ReviewDecision Decision { get; set; }
    public string? Comments { get; set; }
    public string? RequestedChanges { get; set; }
}
