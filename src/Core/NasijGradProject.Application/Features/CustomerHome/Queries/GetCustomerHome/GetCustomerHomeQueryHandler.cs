using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Features.CustomerHome.Dtos;
using NasijGradProject.Application.Features.CustomerHome.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.CustomerHome.Queries.GetCustomerHome;

public sealed class GetCustomerHomeQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetCustomerHomeQuery, CustomerHomeResponse>
{
    private const int HomePreviewSize = 10;

    public async Task<CustomerHomeResponse> Handle(GetCustomerHomeQuery request, CancellationToken cancellationToken)
    {
        // Featured designers: active designer accounts only. No display-order/featured flag exists in schema,
        // so use deterministic ordering (display name, then id).
        var designers = await unitOfWork.GetRepository<Guid, Designer>()
            .BuildQuery(new ActiveDesignersSpec())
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
        var creations = await unitOfWork.GetRepository<Guid, PortfolioItem>()
            .BuildQuery(new PublicPortfolioItemsSpec())
            .Take(HomePreviewSize * 3) // over-fetch then filter invalid URLs in-memory
            .Select(p => new
            {
                p.Id,
                p.Title,
                p.FilePath,
                p.CreatedAtUtc,
                DesignerId = p.Designer.Id,
                DesignerName = p.Designer.Name
            })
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
