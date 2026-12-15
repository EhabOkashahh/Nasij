namespace NasijGradProject.Domain.Entities;

/// <summary>Stored outcome of an idempotent request (per customer, operation scope and key).</summary>
public class IdempotencyRecord : BaseEntity
{
    public Guid CustomerId { get; set; }
    public string Scope { get; set; } = null!;
    public string Key { get; set; } = null!;

    /// <summary>Hash of the canonical request input; a different hash with the same key is a conflict.</summary>
    public string RequestHash { get; set; } = null!;

    public int StatusCode { get; set; }
    public string ResponseJson { get; set; } = null!;
}
