using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Domain.Entities;

/// <summary>Append-only status history row. Written in the same transaction as the status change.</summary>
public class JourneyRequestEvent : BaseEntity
{
    public Guid RequestId { get; set; }
    public JourneyRequest Request { get; set; } = null!;

    public RequestActorRole ActorRole { get; set; }
    public Guid ActorId { get; set; }

    public RequestStatus FromStatus { get; set; }
    public RequestStatus ToStatus { get; set; }

    public string? Note { get; set; }
}
