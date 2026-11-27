using System.Collections.Concurrent;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Repositories;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Infrastructure.Persistence;

public class UnitOfWork(WriteDbContext context) : IUnitOfWork
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public IGenericRepository<TKey, TEntity> GetRepository<TKey, TEntity>() where TEntity : BaseEntity<TKey>
    {
        return (GenericRepository<TKey, TEntity>)_repositories.GetOrAdd(typeof(TEntity), new GenericRepository<TKey, TEntity>(context));
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct)
    {
        return await context.SaveChangesAsync(ct);
    }
}
