using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<UserAccount> Users { get; }
    DbSet<IdentityRole<Guid>> Roles { get; }
    DbSet<IdentityUserRole<Guid>> UserRoles { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
