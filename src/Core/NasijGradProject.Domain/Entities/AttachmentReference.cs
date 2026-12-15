namespace NasijGradProject.Domain.Entities;

/// <summary>
/// Ties an attachment to a draft (while editing) or to a submitted request (frozen). The foreign key to
/// the attachment is Restrict: an attachment that is referenced cannot be deleted.
/// </summary>
public class AttachmentReference : BaseEntity
{
    public Guid AttachmentId { get; set; }
    public Attachment Attachment { get; set; } = null!;

    public Guid? DraftId { get; set; }
    public DesignDraft? Draft { get; set; }

    public Guid? RequestId { get; set; }
    public JourneyRequest? Request { get; set; }
}
