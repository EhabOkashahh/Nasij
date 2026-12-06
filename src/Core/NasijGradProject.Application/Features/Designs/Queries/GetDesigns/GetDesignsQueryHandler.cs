using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesigns;

public sealed class GetDesignsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignsQuery, PaginatedResponse<DesignResponse>>
{
    public async Task<PaginatedResponse<DesignResponse>> Handle(
        GetDesignsQuery request,
        CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = db.Designs
            .AsNoTracking()
            .Include(x => x.Revisions)
            .Where(x => x.DesignerId == request.DesignerId)
            .AsQueryable();

        if (request.Status is { } status)
            query = query.Where(x => x.Status == status);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            query = query.Where(x => x.Title.Contains(term) ||
                                     (x.Description != null && x.Description.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var designs = await query
            .OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var data = designs
            .Select(design => DesignMappings.ToResponse(design, design.Revisions))
            .ToList();

        return new PaginatedResponse<DesignResponse>(pageIndex, pageSize, total, data);
    }
}
