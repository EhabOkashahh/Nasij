using System.Linq.Expressions;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Domain.Contracts;

/// <summary>
/// Declares everything a single-entity query needs: filtering, ordering, paging and
/// related-entity loading. The generic repository and the specification evaluator are
/// the only consumers, so handlers never re-write LINQ query logic.
/// </summary>
/// <remarks>
/// State is read-only from the outside; a specification is built through the
/// <c>Specifications&lt;TKey, TEntity&gt;</c> builder. Composition (<c>And</c>/<c>Or</c>)
/// returns a new instance instead of mutating either operand, so a shared specification
/// is safe to reuse.
/// </remarks>
public interface ISpecifications<TKey, TEntity> where TEntity : BaseEntity<TKey>
{
    /// <summary>Filtering expression. <c>null</c> means "match everything".</summary>
    Expression<Func<TEntity, bool>>? Criteria { get; }

    /// <summary>Ordered list of sort keys; the first is <c>OrderBy*</c>, the rest <c>ThenBy*</c>.</summary>
    IReadOnlyList<OrderDescriptor> OrderDescriptors { get; }

    /// <summary>Related-entity loading operators (supports nested <c>ThenInclude</c>).</summary>
    IReadOnlyList<Func<IQueryable<TEntity>, IQueryable<TEntity>>> IncludeActions { get; }

    /// <summary>Page size. Only honoured when <see cref="IsPaginated"/> is true.</summary>
    int Take { get; }

    /// <summary>Rows to skip. Only honoured when <see cref="IsPaginated"/> is true.</summary>
    int Skip { get; }

    /// <summary>
    /// Whether paging applies at all. Counts, existence checks and single-record reads
    /// always ignore it, regardless of this flag.
    /// </summary>
    bool IsPaginated { get; }

    void AddInclude(Func<IQueryable<TEntity>, IQueryable<TEntity>> action);

    void AddOrder(OrderDescriptor order);
}
