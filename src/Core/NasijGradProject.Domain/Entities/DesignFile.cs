namespace NasijGradProject.Domain.Entities;

/// <summary>A binary/document artifact attached to a design (sketch, tech pack, CAD...).</summary>
public class DesignFile : BaseEntity
{
    public Guid DesignId { get; set; }
    public Design Design { get; set; } = null!;

    public string FileType { get; set; } = null!;
    public string FilePath { get; set; } = null!;
    public string? FileName { get; set; }
}
