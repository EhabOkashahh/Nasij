using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Domain.Contracts;

/// <summary>
/// Generic persistence gateway for one aggregate/entity type. All reads are described by
/// a specification so query logic lives in one place; all writes are staged on the
/// change tracker and committed by <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
public interface IGenericRepository<TKey, TEntity> where TEntity : BaseEntity<TKey>
{
    /// <summary>
    /// Escape hatch for handlers that need to compose their own query (keyset pagination,
    /// provider-specific calls). Applies criteria, ordering and includes but **not**
    /// <c>Skip</c>/<c>Take</c>, so the caller owns paging.
    /// </summary>
    IQueryable<TEntity> BuildQuery(ISpecifications<TKey, TEntity> spec, bool asNoTracking = true);

    /// <summary>Materialises every row matching the specification, including paging.</summary>
    Task<IEnumerable<TEntity>> GetAllAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false);

    /// <summary>
    /// Reads the single entity described by the specification with its eager-loaded
    /// relationships. Applies criteria, ordering and includes but never paging.
    /// </summary>
    Task<TEntity?> GetAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false);

    /// <summary>
    /// Lightweight single-row read: applies criteria and ordering only. Includes and
    /// paging are never applied. Prefer this over <see cref="GetAsync"/> when related
    /// data is not needed.
    /// </summary>
    Task<TEntity?> GetFirstOrDefaultAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false);

    /// <summary>Reads one entity by primary key; no includes and no paging.</summary>
    Task<TEntity?> GetByIdAsync(
        TKey id,
        CancellationToken ct,
        bool changeTracker = false);

    /// <summary>Counts rows matching the criteria only; paging and includes are ignored.</summary>
    Task<int> GetCountAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct = default);

    /// <summary>Whether any row matches the criteria only; paging and includes are ignored.</summary>
    Task<bool> ExistsAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct = default);

    Task AddAsync(TEntity entity, CancellationToken ct = default);

    Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken ct = default);

    /// <summary>Marks an already-tracked/detached entity as modified.</summary>
    void Update(TEntity entity);

    /// <summary>Removes an entity that is already materialised — no extra database round trip.</summary>
    void Delete(TEntity entity);

    /// <summary>Removes an entity by primary key (loads it first).</summary>
    void Delete(TKey key);

    void DeleteRange(IEnumerable<TEntity> entities);
}
