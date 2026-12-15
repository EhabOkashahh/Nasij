using System.Linq.Expressions;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Infrastructure.Persistence;

/// <summary>
/// Turns an <see cref="ISpecifications{TKey,TEntity}"/> into an <see cref="IQueryable{T}"/>
/// by applying its parts in a fixed, predictable order.
/// </summary>
/// <remarks>
/// The evaluator is deliberately split so the repository can pick the exact subset it
/// needs:
/// <list type="bullet">
/// <item>counts and existence checks use criteria only (paging and includes never change a count);</item>
/// <item>single-record reads never apply <c>Skip</c>/<c>Take</c>, so a paged specification
/// cannot accidentally make <c>FirstOrDefault</c> return <c>null</c>.</item>
/// </list>
/// </remarks>
public static class SpecificationsEvaluator
{
    /// <summary>Applies only the filter (no ordering, paging or includes).</summary>
    public static IQueryable<TEntity> ApplyCriteria<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
        => spec.Criteria is null ? inputQuery : inputQuery.Where(spec.Criteria);

    /// <summary>Applies every configured ordering step (first is OrderBy, rest ThenBy).</summary>
    public static IQueryable<TEntity> ApplyOrdering<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
    {
        var query = inputQuery;

        for (var index = 0; index < spec.OrderDescriptors.Count; index++)
        {
            var order = spec.OrderDescriptors[index];
            var methodName = index == 0
                ? order.Descending ? nameof(Queryable.OrderByDescending) : nameof(Queryable.OrderBy)
                : order.Descending ? nameof(Queryable.ThenByDescending) : nameof(Queryable.ThenBy);

            // Use the key's real CLR type as TKey so value types (Guid, DateTime, numeric)
            // are ordered natively instead of being boxed behind a Convert-to-object node.
            var call = Expression.Call(
                typeof(Queryable),
                methodName,
                new[] { typeof(TEntity), order.Key.ReturnType },
                query.Expression,
                Expression.Quote(order.Key));

            query = query.Provider.CreateQuery<TEntity>(call);
        }

        return query;
    }

    /// <summary>Applies <c>Skip</c>/<c>Take</c> when the specification is paginated.</summary>
    public static IQueryable<TEntity> ApplyPaging<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
        => spec.IsPaginated
            ? inputQuery.Skip(spec.Skip).Take(spec.Take)
            : inputQuery;

    /// <summary>Applies every include action (nested <c>ThenInclude</c> is supported by the actions).</summary>
    public static IQueryable<TEntity> ApplyIncludes<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
    {
        var query = inputQuery;

        foreach (var action in spec.IncludeActions)
            query = action(query);

        return query;
    }

    /// <summary>
    /// Full list projection: criteria → ordering → paging → includes.
    /// Used by list reads and by <c>BuildQuery</c> callers that implement their own paging.
    /// </summary>
    public static IQueryable<TEntity> ApplyFull<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
    {
        var query = ApplyCriteria(inputQuery, spec);
        query = ApplyOrdering(query, spec);
        query = ApplyPaging(query, spec);
        query = ApplyIncludes(query, spec);
        return query;
    }

    /// <summary>
    /// Single-record projection with eager loading: criteria → ordering → includes.
    /// <c>Skip</c>/<c>Take</c> are intentionally never applied.
    /// </summary>
    public static IQueryable<TEntity> ApplyForSingleWithIncludes<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
    {
        var query = ApplyCriteria(inputQuery, spec);
        query = ApplyOrdering(query, spec);
        query = ApplyIncludes(query, spec);
        return query;
    }

    /// <summary>
    /// Lightweight single-record projection: criteria → ordering.
    /// Neither includes nor <c>Skip</c>/<c>Take</c> are applied.
    /// </summary>
    public static IQueryable<TEntity> ApplyForSingle<TKey, TEntity>(
        IQueryable<TEntity> inputQuery,
        ISpecifications<TKey, TEntity> spec)
        where TEntity : BaseEntity<TKey>
    {
        var query = ApplyCriteria(inputQuery, spec);
        return ApplyOrdering(query, spec);
    }
}
