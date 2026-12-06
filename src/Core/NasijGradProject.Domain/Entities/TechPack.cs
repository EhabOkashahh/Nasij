namespace NasijGradProject.Domain.Entities;

/// <summary>
/// Persisted factory tech pack generated from a single design revision. The full
/// upstream payload is kept in <see cref="ResponseJson"/> so nothing is lost while
/// the extracted fields stay query-friendly.
/// </summary>
public class TechPack : BaseEntity
{
    public Guid DesignRevisionId { get; set; }
    public DesignRevision DesignRevision { get; set; } = null!;

    public string? StyleId { get; set; }
    public string Status { get; set; } = "ok";

    public string? HtmlUrl { get; set; }
    public string? PdfUrl { get; set; }
    public string? SvgUrl { get; set; }
    public string? ImageUrl { get; set; }

    public string ResponseJson { get; set; } = "{}";
}
