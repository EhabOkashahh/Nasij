using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>
/// A designer-owned garment project. The editable state lives in
/// <see cref="DesignRevision"/> rows; the design only tracks metadata and which
/// revision is currently selected.
/// </summary>
public class Design : BaseEntity
{
    public Guid DesignerId { get; set; }
    public Designer Designer { get; set; } = null!;

    /// <summary>Optional customer brief this design fulfils.</summary>
    public Guid? RequestId { get; set; }
    public DesignRequest? Request { get; set; }

    public string Title { get; set; } = null!;
    public string? Description { get; set; }

    /// <summary>Monotonic design version, separate from the revision number.</summary>
    public int Version { get; set; } = 1;

    public DesignStatus Status { get; set; } = DesignStatus.Active;

    /// <summary>Points at the revision the UI should open. Not a database FK.</summary>
    public Guid? CurrentRevisionId { get; set; }

    public ICollection<DesignRevision> Revisions { get; set; } = new List<DesignRevision>();
    public ICollection<DesignReview> Reviews { get; set; } = new List<DesignReview>();
    public ICollection<DesignFile> Files { get; set; } = new List<DesignFile>();
    public ICollection<DesignMaterial> Materials { get; set; } = new List<DesignMaterial>();
}
