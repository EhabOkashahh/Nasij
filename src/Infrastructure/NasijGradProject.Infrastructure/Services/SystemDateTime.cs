using NasijGradProject.Domain.Interfaces;

namespace NasijGradProject.Infrastructure.Services;

public class SystemDateTime : IDateTime
{
    public DateTime UtcNow => DateTime.UtcNow;
}
