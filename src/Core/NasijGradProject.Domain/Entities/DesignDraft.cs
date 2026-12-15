using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A resumable customer design draft. The brief is stored as JSON, replaced as a whole.</summary>
public class DesignDraft : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DraftStatus Status { get; set; } = DraftStatus.Draft;
    public string? CurrentStep { get; set; }
    public string? BriefJson { get; set; }

    /// <summary>Optimistic concurrency version; travels in If-Match/ETag.</summary>
    public int Version { get; set; } = 1;

    public DateTime? SubmittedAtUtc { get; set; }

    public JourneyRequest? Request { get; set; }
    public ICollection<AttachmentReference> AttachmentReferences { get; set; } = new List<AttachmentReference>();
}
