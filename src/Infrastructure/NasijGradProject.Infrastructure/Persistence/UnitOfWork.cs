using System.Collections.Concurrent;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Repositories;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Infrastructure.Persistence;

/// <summary>
/// Scoped unit of work over <see cref="WriteDbContext"/>. Repository instances are cached
/// for the lifetime of the unit of work so every operation shares one change tracker and
/// one transaction on save.
/// </summary>
public class UnitOfWork(WriteDbContext context) : IUnitOfWork
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public IGenericRepository<TKey, TEntity> GetRepository<TKey, TEntity>()
        where TEntity : BaseEntity<TKey>
    {
        return (IGenericRepository<TKey, TEntity>)_repositories.GetOrAdd(
            typeof(TEntity),
            _ => new GenericRepository<TKey, TEntity>(context));
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return await context.SaveChangesAsync(ct);
    }
}
