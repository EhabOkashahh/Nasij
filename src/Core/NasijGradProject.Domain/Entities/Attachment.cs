using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>A customer-owned uploaded file. Content type is detected from the bytes, never the name.</summary>
public class Attachment : BaseEntity
{
    public Guid CustomerId { get; set; }

    public AttachmentPurpose Purpose { get; set; }
    public AttachmentStatus Status { get; set; } = AttachmentStatus.Ready;

    public string ContentType { get; set; } = null!;
    public long SizeBytes { get; set; }
    public string StorageKey { get; set; } = null!;
    public string? OriginalFileName { get; set; }

    public ICollection<AttachmentReference> References { get; set; } = new List<AttachmentReference>();
}
