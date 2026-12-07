using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Infrastructure.Persistence.Write;

namespace NasijGradProject.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IGenericRepository{TKey,TEntity}"/>.
/// Every read honours the specification through <see cref="SpecificationsEvaluator"/>;
/// the repository never applies paging to a single-record read or a count.
/// </summary>
public class GenericRepository<TKey, TEntity>(WriteDbContext context)
    : IGenericRepository<TKey, TEntity>
    where TEntity : BaseEntity<TKey>
{
    private IQueryable<TEntity> InputQuery => context.Set<TEntity>();

    public IQueryable<TEntity> BuildQuery(ISpecifications<TKey, TEntity> spec, bool asNoTracking = true)
    {
        var query = SpecificationsEvaluator.ApplyCriteria(InputQuery, spec);
        query = SpecificationsEvaluator.ApplyOrdering(query, spec);
        query = SpecificationsEvaluator.ApplyIncludes(query, spec);

        return asNoTracking ? query.AsNoTracking() : query;
    }

    public async Task<IEnumerable<TEntity>> GetAllAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false)
    {
        var query = SpecificationsEvaluator.ApplyFull(InputQuery, spec);

        return changeTracker
            ? await query.ToListAsync(ct)
            : await query.AsNoTracking().ToListAsync(ct);
    }

    public async Task<TEntity?> GetAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false)
    {
        var query = SpecificationsEvaluator.ApplyForSingleWithIncludes(InputQuery, spec);

        return changeTracker
            ? await query.FirstOrDefaultAsync(ct)
            : await query.AsNoTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<TEntity?> GetFirstOrDefaultAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct,
        bool changeTracker = false)
    {
        // Criteria + ordering only: no includes, and explicitly no paging, so a paged
        // specification can never make a single-record lookup return null.
        var query = SpecificationsEvaluator.ApplyForSingle(InputQuery, spec);

        return changeTracker
            ? await query.FirstOrDefaultAsync(ct)
            : await query.AsNoTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<TEntity?> GetByIdAsync(
        TKey id,
        CancellationToken ct,
        bool changeTracker = false)
    {
        // Build "entity.Id == id" explicitly. A generic `entity.Id.Equals(id)` binds to
        // object.Equals (boxing, and a null reference for reference-type keys), and
        // EqualityComparer<TKey>.Default.Equals is a static call relational providers
        // cannot translate. An Expression.Equal node translates to a plain SQL equality.
        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        var idProperty = Expression.Property(parameter, nameof(BaseEntity<TKey>.Id));
        var predicate = Expression.Lambda<Func<TEntity, bool>>(
            Expression.Equal(idProperty, Expression.Constant(id, typeof(TKey))),
            parameter);

        var query = InputQuery.Where(predicate);

        return changeTracker
            ? await query.FirstOrDefaultAsync(ct)
            : await query.AsNoTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<int> GetCountAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct = default)
    {
        // Criteria only: Skip/Take and includes must never influence a count.
        var query = SpecificationsEvaluator.ApplyCriteria(InputQuery, spec);

        return await query.CountAsync(ct);
    }

    public async Task<bool> ExistsAsync(
        ISpecifications<TKey, TEntity> spec,
        CancellationToken ct = default)
    {
        // Criteria only: Skip/Take and includes must never influence existence.
        var query = SpecificationsEvaluator.ApplyCriteria(InputQuery, spec);

        return await query.AnyAsync(ct);
    }

    public async Task AddAsync(TEntity entity, CancellationToken ct = default)
    {
        await context.Set<TEntity>().AddAsync(entity, ct);
    }

    public async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken ct = default)
    {
        await context.Set<TEntity>().AddRangeAsync(entities, ct);
    }

    public void Update(TEntity entity)
    {
        context.Set<TEntity>().Update(entity);
    }

    public void Delete(TEntity entity)
    {
        context.Set<TEntity>().Remove(entity);
    }

    public void Delete(TKey key)
    {
        var entity = context.Set<TEntity>().Find(key);
        if (entity is not null)
            context.Set<TEntity>().Remove(entity);
    }

    public void DeleteRange(IEnumerable<TEntity> entities)
    {
        context.Set<TEntity>().RemoveRange(entities);
    }
}
