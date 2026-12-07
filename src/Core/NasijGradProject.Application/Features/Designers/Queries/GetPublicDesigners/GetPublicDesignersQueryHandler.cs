using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

public sealed class GetPublicDesignersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPublicDesignersQuery, CursorPageResponse<DesignerCardDto>>
{
    public async Task<CursorPageResponse<DesignerCardDto>> Handle(GetPublicDesignersQuery request, CancellationToken cancellationToken)
    {
        var limit = CursorPagination.NormalizeLimit(request.Limit);
        DesignerCursor? cursor = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor))
            CursorToken.TryDecode(request.Cursor, out cursor);

        var query = db.Users
            .AsNoTracking()
            .OfType<NasijGradProject.Domain.Entities.Designer>()
            .Where(d => d.Role == Role.Designer && d.AccountStatus == AccountStatus.Active);

        if (cursor is not null)
        {
            // Stable ordering: Name asc, Id asc (Id is deterministic tie-breaker)
            query = query.Where(d =>
                string.Compare(d.Name, cursor.Name) > 0
                || (d.Name == cursor.Name && d.Id.CompareTo(cursor.Id) > 0));
        }

        var rows = await query
            .OrderBy(d => d.Name)
            .ThenBy(d => d.Id)
            .Take(limit + 1)
            .Select(d => new
            {
                d.Id,
                d.Name,
                d.Specialization
            })
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > limit;
        var pageRows = hasMore ? rows.Take(limit).ToList() : rows;

        var items = pageRows
            .Select(d => new DesignerCardDto(
                d.Id.ToString(),
                d.Name,
                PortraitUrl: null,
                Specialties: GetCustomerHomeQueryHandler.MapSpecialties(d.Specialization),
                RatingAverage: null,
                ReviewCount: 0))
            .ToList();

        string? nextCursor = null;
        if (hasMore)
        {
            var last = pageRows[^1];
            nextCursor = CursorToken.Encode(new DesignerCursor(last.Name, last.Id));
        }

        return new CursorPageResponse<DesignerCardDto>(items, nextCursor);
    }
}
