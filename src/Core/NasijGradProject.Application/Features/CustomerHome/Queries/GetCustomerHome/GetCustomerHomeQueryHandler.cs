using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;

public sealed class GetCustomerHomeQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetCustomerHomeQuery, CustomerHomeResponse>
{
    private const int HomePreviewSize = 10;

    public async Task<CustomerHomeResponse> Handle(GetCustomerHomeQuery request, CancellationToken cancellationToken)
    {
        // Featured designers: active designer accounts only. No display-order/featured flag exists in schema,
        // so use deterministic ordering (display name, then id).
        var designers = await db.Users
            .AsNoTracking()
            .OfType<NasijGradProject.Domain.Entities.Designer>()
            .Where(d => d.Role == Role.Designer && d.AccountStatus == AccountStatus.Active)
            .OrderBy(d => d.Name)
            .ThenBy(d => d.Id)
            .Take(HomePreviewSize)
            .Select(d => new
            {
                d.Id,
                d.Name,
                d.Specialization
            })
            .ToListAsync(cancellationToken);

        var designerCards = designers
            .Select(d => new DesignerCardDto(
                d.Id.ToString(),
                d.Name,
                PortraitUrl: null,
                Specialties: MapSpecialties(d.Specialization),
                RatingAverage: null,
                ReviewCount: 0))
            .ToList();

        // Creations: PortfolioItems have no publication/status field in the current schema.
        // Return only items with a valid absolute HTTPS cover URL and an active designer owner.
        // Exclude items that cannot satisfy contract-required coverUrl.
        var creations = await db.PortfolioItems
            .AsNoTracking()
            .Where(p => p.FilePath != null)
            .Join(
                db.Users.AsNoTracking().OfType<NasijGradProject.Domain.Entities.Designer>()
                    .Where(d => d.Role == Role.Designer && d.AccountStatus == AccountStatus.Active),
                p => p.DesignerId,
                d => d.Id,
                (p, d) => new
                {
                    p.Id,
                    p.Title,
                    p.FilePath,
                    p.CreatedAtUtc,
                    DesignerId = d.Id,
                    DesignerName = d.Name
                })
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Take(HomePreviewSize * 3) // over-fetch then filter invalid URLs in-memory
            .ToListAsync(cancellationToken);

        var creationCards = creations
            .Where(x => IsAbsoluteHttpsUrl(x.FilePath))
            .Take(HomePreviewSize)
            .Select(x => new CreationCardDto(
                x.Id.ToString(),
                x.Title,
                x.FilePath!,
                x.DesignerId.ToString(),
                x.DesignerName))
            .ToList();

        // Continue project: DesignRequests are customer-owned but the contract requires
        // thumbnailUrl and milestoneLabel (non-null strings) with no existing schema source.
        // Return null rather than fabricating values.
        // unread notifications / featured garments / categories: no schema source => contract-safe defaults.
        return new CustomerHomeResponse(
            UnreadNotificationCount: 0,
            FeaturedGarments: Array.Empty<FeaturedGarmentDto>(),
            ContinueProject: null,
            Designers: designerCards,
            Categories: Array.Empty<CategoryCardDto>(),
            Creations: creationCards);
    }

    internal static IReadOnlyList<string> MapSpecialties(string? specialization)
    {
        if (string.IsNullOrWhiteSpace(specialization))
            return Array.Empty<string>();

        var parts = specialization
            .Split(new[] { ',', ';', '|', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return parts.Count > 0 ? parts : Array.Empty<string>();
    }

    internal static bool IsAbsoluteHttpsUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && uri.Scheme == Uri.UriSchemeHttps;
    }
}
