using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevision;

public sealed class GetDesignRevisionQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignRevisionQuery, DesignRevisionResponse>
{
    public async Task<DesignRevisionResponse> Handle(
        GetDesignRevisionQuery request,
        CancellationToken cancellationToken)
    {
        var revision = await db.DesignRevisions
            .AsNoTracking()
            .Include(x => x.Design)
            .FirstOrDefaultAsync(
                x => x.Id == request.RevisionId &&
                     x.DesignId == request.DesignId &&
                     x.Design.DesignerId == request.DesignerId,
                cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);

        return DesignMappings.ToResponse(revision);
    }
}
