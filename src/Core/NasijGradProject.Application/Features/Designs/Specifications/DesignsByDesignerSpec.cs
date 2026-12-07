using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Specifications;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Designs.Specifications;

/// <summary>
/// Paged design list for one designer. Filter: owner, optional status, optional
/// title/description search. Sort: most recently touched first (UpdatedAtUtc, falling
/// back to CreatedAtUtc), with the id as a deterministic tie-breaker.
/// </summary>
public sealed class DesignsByDesignerSpec : Specifications<Guid, Design>
{
    public DesignsByDesignerSpec(
        Guid designerId,
        DesignStatus? status,
        string? search,
        int pageIndex,
        int pageSize)
        : base(BuildCriteria(designerId, status, search))
    {
        AddInclude(query => query.Include(x => x.Revisions));

        OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc)
            .ThenByDescending(x => x.Id);

        ApplyPagination(pageIndex, pageSize);
    }

    private static Expression<Func<Design, bool>> BuildCriteria(
        Guid designerId,
        DesignStatus? status,
        string? search)
    {
        var criteria = (Expression<Func<Design, bool>>)(x => x.DesignerId == designerId);

        if (status is { } value)
            criteria = criteria.And(x => x.Status == value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            criteria = criteria.And(x =>
                x.Title.Contains(term) ||
                (x.Description != null && x.Description.Contains(term)));
        }

        return criteria;
    }
}
