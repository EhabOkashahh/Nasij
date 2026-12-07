using System.Linq.Expressions;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.CustomerHome.Specifications;

/// <summary>
/// Public portfolio items: have a cover path and belong to an active designer.
/// Ordered newest first with the id as a deterministic tie-breaker; an optional keyset
/// anchor continues a cursor page.
/// </summary>
public sealed class PublicPortfolioItemsSpec : Specifications<Guid, PortfolioItem>
{
    public PublicPortfolioItemsSpec(DateTime? afterCreatedAtUtc = null, Guid? afterId = null)
        : base(BuildCriteria(afterCreatedAtUtc, afterId))
    {
        OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id);
    }

    private static Expression<Func<PortfolioItem, bool>> BuildCriteria(
        DateTime? afterCreatedAtUtc,
        Guid? afterId)
    {
        var criteria = (Expression<Func<PortfolioItem, bool>>)(item =>
            item.FilePath != null &&
            item.Designer.Role == Role.Designer &&
            item.Designer.AccountStatus == AccountStatus.Active);

        if (afterCreatedAtUtc is { } createdAt && afterId is { } id)
        {
            criteria = criteria.And(item =>
                item.CreatedAtUtc < createdAt ||
                (item.CreatedAtUtc == createdAt && item.Id.CompareTo(id) < 0));
        }

        return criteria;
    }
}
