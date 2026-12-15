using System.Linq.Expressions;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Specifications;

/// <summary>
/// Composition helpers for specifications and for raw criteria expressions.
/// </summary>
/// <remarks>
/// All combinators are pure: they never mutate their operands and always return a new
/// specification, so a specification instance can be cached or reused safely.
/// </remarks>
public static class SpecificationExtensions
{
    /// <summary>Combines two specifications with a logical AND, returning a new specification.</summary>
    public static ISpecifications<TKey, TEntity> And<TKey, TEntity>(
        this ISpecifications<TKey, TEntity> left,
        ISpecifications<TKey, TEntity> right)
        where TEntity : BaseEntity<TKey>
        => Combine(left, right, Expression.AndAlso);

    /// <summary>Combines two specifications with a logical OR, returning a new specification.</summary>
    public static ISpecifications<TKey, TEntity> Or<TKey, TEntity>(
        this ISpecifications<TKey, TEntity> left,
        ISpecifications<TKey, TEntity> right)
        where TEntity : BaseEntity<TKey>
        => Combine(left, right, Expression.OrElse);

    /// <summary>Combines two predicates with a logical AND, returning a new predicate.</summary>
    public static Expression<Func<TEntity, bool>> And<TEntity>(
        this Expression<Func<TEntity, bool>> left,
        Expression<Func<TEntity, bool>> right)
        => CombinePredicates(left, right, Expression.AndAlso);

    /// <summary>Combines two predicates with a logical OR, returning a new predicate.</summary>
    public static Expression<Func<TEntity, bool>> Or<TEntity>(
        this Expression<Func<TEntity, bool>> left,
        Expression<Func<TEntity, bool>> right)
        => CombinePredicates(left, right, Expression.OrElse);

    private static ISpecifications<TKey, TEntity> Combine<TKey, TEntity>(
        ISpecifications<TKey, TEntity> left,
        ISpecifications<TKey, TEntity> right,
        Func<Expression, Expression, BinaryExpression> merge)
        where TEntity : BaseEntity<TKey>
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var criteria = left.Criteria is null
            ? right.Criteria
            : right.Criteria is null
                ? left.Criteria
                : CombinePredicates(left.Criteria, right.Criteria, merge);

        var combined = new Specifications<TKey, TEntity>(criteria);

        foreach (var order in left.OrderDescriptors)
            combined.AddOrder(order);

        foreach (var order in right.OrderDescriptors)
            combined.AddOrder(order);

        foreach (var include in left.IncludeActions)
            combined.AddInclude(include);

        foreach (var include in right.IncludeActions)
            combined.AddInclude(include);

        // Paging only makes sense for the left-hand (primary) specification; a
        // composed filter must not silently acquire the right-hand page window.
        if (left.IsPaginated)
            combined.ApplyOffsetPaging(left.Skip, left.Take);

        return combined;
    }

    private static Expression<Func<TEntity, bool>> CombinePredicates<TEntity>(
        Expression<Func<TEntity, bool>> left,
        Expression<Func<TEntity, bool>> right,
        Func<Expression, Expression, BinaryExpression> merge)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        var parameter = left.Parameters[0];
        var rightBody = new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body);

        return Expression.Lambda<Func<TEntity, bool>>(
            merge(left.Body, rightBody!),
            parameter);
    }

    /// <summary>Rewrites a lambda parameter to another parameter instance.</summary>
    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node)
            => node == from ? to : base.VisitParameter(node);
    }
}
