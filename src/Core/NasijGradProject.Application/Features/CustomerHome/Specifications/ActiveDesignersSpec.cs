using System.Linq.Expressions;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.CustomerHome.Specifications;

/// <summary>
/// Active designer accounts ordered by display name then id. An optional keyset anchor
/// (<paramref name="afterName"/>, <paramref name="afterId"/>) continues a cursor page.
/// </summary>
public sealed class ActiveDesignersSpec : Specifications<Guid, Designer>
{
    public ActiveDesignersSpec(string? afterName = null, Guid? afterId = null)
        : base(BuildCriteria(afterName, afterId))
    {
        OrderBy(designer => designer.Name).ThenBy(designer => designer.Id);
    }

    private static Expression<Func<Designer, bool>> BuildCriteria(string? afterName, Guid? afterId)
    {
        var criteria = (Expression<Func<Designer, bool>>)(designer =>
            designer.Role == Role.Designer &&
            designer.AccountStatus == AccountStatus.Active);

        if (afterName is not null && afterId is { } id)
        {
            var name = afterName;
            criteria = criteria.And(designer =>
                string.Compare(designer.Name, name) > 0 ||
                (designer.Name == name && designer.Id.CompareTo(id) > 0));
        }

        return criteria;
    }
}
