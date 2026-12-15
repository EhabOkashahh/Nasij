using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Discovery;

internal static class DesignerLookup
{
    public static Task<Designer?> FindAsync(IApplicationDbContext db, Guid designerId, CancellationToken ct) =>
        db.Users.OfType<Designer>()
            .FirstOrDefaultAsync(d => d.Id == designerId && d.AccountStatus == AccountStatus.Active, ct);

    public static async Task<IReadOnlyList<Designer>> RequireAsync(
        IApplicationDbContext db, Guid designerId, CancellationToken ct) =>
        [(await FindAsync(db, designerId, ct)) ?? throw new NotFoundException(ErrorCodes.DesignerNotFound)];
}

public sealed record GetDesignersQuery(
    string? Search, string? Specialization, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<DesignerSummaryResponse>>;

public sealed class GetDesignersQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignersQuery, PaginatedResponse<DesignerSummaryResponse>>
{
    public async Task<PaginatedResponse<DesignerSummaryResponse>> Handle(GetDesignersQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);

        var query = db.Users.OfType<Designer>().Where(d => d.AccountStatus == AccountStatus.Active);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            query = query.Where(d => d.Name.ToLower().Contains(term) || d.Specialization.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(request.Specialization))
        {
            var spec = request.Specialization.Trim().ToLower();
            query = query.Where(d => d.Specialization.ToLower().Contains(spec));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(d => d.Name)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new { d.Id, d.Name, d.Specialization, d.Bio, d.ExperienceYears })
            .ToListAsync(ct);

        var ids = rows.Select(r => r.Id).ToList();
        var availability = await db.DesignerAvailabilities
            .Where(a => ids.Contains(a.DesignerId) && a.IsAvailable)
            .Select(a => new { a.DesignerId, a.Garment })
            .ToListAsync(ct);

        var garmentsByDesigner = availability
            .GroupBy(a => a.DesignerId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(x => x.Garment).OrderBy(x => x).ToList());

        var data = rows
            .Select(r => new DesignerSummaryResponse(
                r.Id, r.Name, r.Specialization, r.Bio, r.ExperienceYears,
                garmentsByDesigner.TryGetValue(r.Id, out var garments) ? garments : []))
            .ToList();

        return new PaginatedResponse<DesignerSummaryResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetDesignerProfileQuery(Guid DesignerId) : IRequest<DesignerSummaryResponse>;

public sealed class GetDesignerProfileQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignerProfileQuery, DesignerSummaryResponse>
{
    public async Task<DesignerSummaryResponse> Handle(GetDesignerProfileQuery request, CancellationToken ct)
    {
        var designer = await DesignerLookup.FindAsync(db, request.DesignerId, ct)
                       ?? throw new NotFoundException(ErrorCodes.DesignerNotFound);

        var garments = await db.DesignerAvailabilities
            .Where(a => a.DesignerId == designer.Id && a.IsAvailable)
            .Select(a => a.Garment)
            .ToListAsync(ct);

        return new DesignerSummaryResponse(
            designer.Id, designer.Name, designer.Specialization, designer.Bio, designer.ExperienceYears,
            garments.OrderBy(g => g).ToList());
    }
}

public sealed record GetDesignerPortfolioQuery(Guid DesignerId, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<PortfolioItemResponse>>;

public sealed class GetDesignerPortfolioQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignerPortfolioQuery, PaginatedResponse<PortfolioItemResponse>>
{
    public async Task<PaginatedResponse<PortfolioItemResponse>> Handle(
        GetDesignerPortfolioQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);
        await DesignerLookup.RequireAsync(db, request.DesignerId, ct);

        var query = db.PortfolioItems.Where(p => p.DesignerId == request.DesignerId);
        var total = await query.CountAsync(ct);
        var data = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PortfolioItemResponse(
                p.Id, p.ItemNumber, p.Title, p.Description, p.FilePath, p.CreatedAtUtc))
            .ToListAsync(ct);

        return new PaginatedResponse<PortfolioItemResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetDesignerReviewsQuery(Guid DesignerId, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<DesignerReviewResponse>>;

public sealed class GetDesignerReviewsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignerReviewsQuery, PaginatedResponse<DesignerReviewResponse>>
{
    public async Task<PaginatedResponse<DesignerReviewResponse>> Handle(
        GetDesignerReviewsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);
        await DesignerLookup.RequireAsync(db, request.DesignerId, ct);

        var designIds = db.Designs.Where(d => d.DesignerId == request.DesignerId).Select(d => d.Id);
        var query = db.DesignReviews.Where(r => designIds.Contains(r.DesignId));

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var data = rows
            .Select(r => new DesignerReviewResponse(
                r.Id,
                r.DesignId,
                JourneyEnumText.ToApi(r.ReviewType),
                JourneyEnumText.ToApi(r.Decision),
                r.Comments,
                r.RequestedChanges,
                r.CreatedAtUtc))
            .ToList();

        return new PaginatedResponse<DesignerReviewResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record GetDesignOptionsQuery(Guid DesignerId, string? Locale) : IRequest<DesignOptionsResponse>;

public sealed class GetDesignOptionsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignOptionsQuery, DesignOptionsResponse>
{
    public async Task<DesignOptionsResponse> Handle(GetDesignOptionsQuery request, CancellationToken ct)
    {
        await DesignerLookup.RequireAsync(db, request.DesignerId, ct);

        var locale = string.Equals(request.Locale?.Trim(), "ar", StringComparison.OrdinalIgnoreCase) ? "ar" : "en";
        var garments = (await db.DesignerAvailabilities
                .Where(a => a.DesignerId == request.DesignerId && a.IsAvailable)
                .Select(a => a.Garment)
                .ToListAsync(ct))
            .Where(JourneyCatalog.IsGarment)
            .OrderBy(g => Array.IndexOf(JourneyCatalog.Garments, g))
            .ToList();

        var options = await db.DesignCatalogOptions
            .Where(o => o.IsActive && (o.Garment == "" || garments.Contains(o.Garment)))
            .OrderBy(o => o.SortOrder)
            .ToListAsync(ct);

        DesignOptionItem Item(DesignCatalogOption o) => new(o.Key, locale == "ar" ? o.NameAr : o.NameEn);

        var styles = garments.ToDictionary(
            g => g,
            g => (IReadOnlyList<DesignOptionItem>)options
                .Where(o => o.Category == "style" && o.Garment == g)
                .Select(Item)
                .ToList());

        var details = options
            .Where(o => o.Category == "detail")
            .GroupBy(o => o.SubKey)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<DesignOptionItem>)g.Select(Item).ToList());

        var extras = options.Where(o => o.Category == "extra").Select(Item).ToList();

        var rules = garments.ToDictionary(
            g => g,
            g => new GarmentMeasurementRuleResponse(
                JourneyCatalog.RequiredMeasurementFields[g],
                JourneyCatalog.IsShirt(g)));

        return new DesignOptionsResponse(
            request.DesignerId,
            locale,
            options.Where(o => o.Category == "garment" && garments.Contains(o.Key)).Select(Item).ToList(),
            styles,
            options.Where(o => o.Category == "color").Select(Item).ToList(),
            options.Where(o => o.Category == "fit").Select(Item).ToList(),
            options.Where(o => o.Category == "material").Select(Item).ToList(),
            details,
            extras,
            JourneyCatalog.Sizes,
            new MeasurementRulesResponse(JourneyCatalog.Units, rules));
    }
}
