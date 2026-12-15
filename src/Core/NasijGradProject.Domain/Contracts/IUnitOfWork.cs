using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Domain.Contracts;

/// <summary>
/// Transaction boundary for write operations: hands out cached generic repositories and
/// commits all staged changes in one <c>SaveChanges</c> call.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Returns the repository for <typeparamref name="TEntity"/>. Repositories are cached
    /// per unit of work, so repeated calls share the same EF Core change tracker.
    /// </summary>
    IGenericRepository<TKey, TEntity> GetRepository<TKey, TEntity>()
        where TEntity : BaseEntity<TKey>;

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
