using MediatR;

namespace NasijGradProject.Domain.Events;

public interface IDomainEvent : INotification
{
    DateTime OccurredOn { get; }
}
