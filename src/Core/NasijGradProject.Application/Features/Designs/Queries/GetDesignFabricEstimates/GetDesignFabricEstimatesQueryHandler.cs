using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignFabricEstimates;

public sealed class GetDesignFabricEstimatesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignFabricEstimatesQuery, IReadOnlyList<FabricEstimateResponse>>
{
    public async Task<IReadOnlyList<FabricEstimateResponse>> Handle(
        GetDesignFabricEstimatesQuery request,
        CancellationToken cancellationToken)
    {
        var designExists = await db.Designs
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == request.DesignId && x.DesignerId == request.DesignerId,
                cancellationToken);

        if (!designExists)
            throw new NotFoundException(ErrorCodes.DesignNotFound);

        var estimates = await db.FabricEstimates
            .AsNoTracking()
            .Include(x => x.DesignRevision)
            .Where(x => x.DesignRevision.DesignId == request.DesignId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return estimates.Select(DesignMappings.ToResponse).ToList();
    }
}
