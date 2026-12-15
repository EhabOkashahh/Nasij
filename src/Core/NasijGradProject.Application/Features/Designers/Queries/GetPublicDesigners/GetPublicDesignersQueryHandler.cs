using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Pagination;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;
using NasijGradProject.Application.Features.CustomerHome.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designers.Queries.GetPublicDesigners;

public sealed class GetPublicDesignersQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetPublicDesignersQuery, CursorPageResponse<DesignerCardDto>>
{
    public async Task<CursorPageResponse<DesignerCardDto>> Handle(GetPublicDesignersQuery request, CancellationToken cancellationToken)
    {
        var limit = CursorPagination.NormalizeLimit(request.Limit);
        DesignerCursor? cursor = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor))
            CursorToken.TryDecode(request.Cursor, out cursor);

        // Cursor bound is part of the criteria; ordering (Name, Id) is applied by the
        // specification. BuildQuery never pages, so the +1 probe stays in the handler.
        var spec = new ActiveDesignersSpec(cursor?.Name, cursor?.Id);
        var query = unitOfWork.GetRepository<Guid, Designer>().BuildQuery(spec);

        var rows = await query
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
