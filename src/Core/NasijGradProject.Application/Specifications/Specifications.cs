using System.Linq.Expressions;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Specifications;

/// <summary>
/// Builds a query description: filter, ordering, paging and includes.
/// Instances are configured once and then handed to the repository; every ordering
/// call appends a step, so <c>OrderBy(...).ThenBy(...)</c> produces a deterministic,
/// multi-column sort.
/// </summary>
public class Specifications<TKey, TEntity> : ISpecifications<TKey, TEntity>
    where TEntity : BaseEntity<TKey>
{
    private readonly List<OrderDescriptor> _orderDescriptors = new();
    private readonly List<Func<IQueryable<TEntity>, IQueryable<TEntity>>> _includeActions = new();

    public Specifications(Expression<Func<TEntity, bool>>? expression = null)
    {
        Criteria = expression;
    }

    public Expression<Func<TEntity, bool>>? Criteria { get; }

    public IReadOnlyList<OrderDescriptor> OrderDescriptors => _orderDescriptors;

    public IReadOnlyList<Func<IQueryable<TEntity>, IQueryable<TEntity>>> IncludeActions => _includeActions;

    public int Take { get; private set; }

    public int Skip { get; private set; }

    public bool IsPaginated { get; private set; }

    /// <summary>
    /// Sets <see cref="Skip"/>/<see cref="Take"/> from 1-based page numbers. Ignored
    /// unless both values are supplied, matching the previous behaviour.
    /// </summary>
    public void ApplyPagination(int? pageIndex, int? pageSize)
    {
        if (pageIndex.HasValue && pageSize.HasValue)
        {
            Skip = (pageIndex.Value - 1) * pageSize.Value;
            Take = pageSize.Value;
            IsPaginated = true;
        }
    }

    /// <summary>Sets paging directly from a 0-based offset and page size.</summary>
    public void ApplyOffsetPaging(int skip, int take)
    {
        Skip = skip;
        Take = take;
        IsPaginated = true;
    }

    public Specifications<TKey, TEntity> OrderBy<TProperty>(Expression<Func<TEntity, TProperty>> keySelector)
        => AddOrdering(keySelector, descending: false);

    public Specifications<TKey, TEntity> OrderByDescending<TProperty>(Expression<Func<TEntity, TProperty>> keySelector)
        => AddOrdering(keySelector, descending: true);

    public Specifications<TKey, TEntity> ThenBy<TProperty>(Expression<Func<TEntity, TProperty>> keySelector)
        => AddOrdering(keySelector, descending: false);

    public Specifications<TKey, TEntity> ThenByDescending<TProperty>(Expression<Func<TEntity, TProperty>> keySelector)
        => AddOrdering(keySelector, descending: true);

    public void AddOrder(OrderDescriptor order)
    {
        ArgumentNullException.ThrowIfNull(order);
        _orderDescriptors.Add(order);
    }

    public void AddInclude(Func<IQueryable<TEntity>, IQueryable<TEntity>> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _includeActions.Add(action);
    }

    private Specifications<TKey, TEntity> AddOrdering(LambdaExpression keySelector, bool descending)
    {
        AddOrder(new OrderDescriptor(keySelector, descending));
        return this;
    }
}
