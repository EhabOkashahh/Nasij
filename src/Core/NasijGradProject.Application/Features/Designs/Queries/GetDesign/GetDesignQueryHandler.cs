using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesign;

public sealed class GetDesignQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignQuery, DesignDetailResponse>
{
    public async Task<DesignDetailResponse> Handle(
        GetDesignQuery request,
        CancellationToken cancellationToken)
    {
        var design = await db.Designs
            .AsNoTracking()
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(
                x => x.Id == request.DesignId && x.DesignerId == request.DesignerId,
                cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        return DesignMappings.ToDetail(design, design.Revisions);
    }
}
