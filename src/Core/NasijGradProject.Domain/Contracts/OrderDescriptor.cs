using System.Linq.Expressions;

namespace NasijGradProject.Domain.Contracts;

/// <summary>
/// A single ordering step of a specification. The key is kept as a
/// <see cref="LambdaExpression"/> (rather than a boxed <c>object</c> selector) so the
/// evaluator can build <c>Queryable.OrderBy&lt;TEntity, TKey&gt;</c> with the property's
/// real type — value types such as <c>Guid</c> and <c>DateTime</c> then translate to SQL
/// without a <c>Convert</c> node.
/// </summary>
public sealed class OrderDescriptor
{
    public OrderDescriptor(LambdaExpression key, bool descending)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Descending = descending;
    }

    /// <summary>The key selector, e.g. <c>x =&gt; x.Name</c>.</summary>
    public LambdaExpression Key { get; }

    /// <summary>True for <c>OrderByDescending</c>/<c>ThenByDescending</c>.</summary>
    public bool Descending { get; }
}
