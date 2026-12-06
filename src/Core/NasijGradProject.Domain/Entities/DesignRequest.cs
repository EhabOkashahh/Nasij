namespace NasijGradProject.Domain.Entities;

/// <summary>A custom-design brief submitted by a customer.</summary>
public class DesignRequest : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public string Title { get; set; } = null!;
    public string? Description { get; set; }
    public string? ProductCategory { get; set; }
    public decimal? Budget { get; set; }

    public ICollection<Design> Designs { get; set; } = new List<Design>();
}
