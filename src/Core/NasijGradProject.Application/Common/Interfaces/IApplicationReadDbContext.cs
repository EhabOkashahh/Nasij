using Microsoft.EntityFrameworkCore;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Common.Interfaces;

public interface IApplicationReadDbContext
{
    DbSet<UserSummary> UserSummaries { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
