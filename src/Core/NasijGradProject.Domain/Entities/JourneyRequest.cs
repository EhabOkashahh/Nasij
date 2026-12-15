using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A submitted design request. Created exactly once per draft with frozen snapshots.</summary>
public class JourneyRequest : BaseEntity
{
    public Guid DraftId { get; set; }
    public DesignDraft Draft { get; set; } = null!;

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public Guid DesignerId { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    public string BriefSnapshotJson { get; set; } = null!;
    public string? MeasurementSnapshotJson { get; set; }

    public DateOnly? DeadlineDate { get; set; }
    public int? BudgetPiasters { get; set; }

    public ICollection<JourneyRequestEvent> Events { get; set; } = new List<JourneyRequestEvent>();
    public ICollection<AttachmentReference> AttachmentReferences { get; set; } = new List<AttachmentReference>();
}
