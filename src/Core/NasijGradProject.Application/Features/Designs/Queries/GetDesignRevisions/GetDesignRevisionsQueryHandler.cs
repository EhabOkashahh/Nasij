using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevisions;

public sealed class GetDesignRevisionsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetDesignRevisionsQuery, IReadOnlyList<DesignRevisionResponse>>
{
    public async Task<IReadOnlyList<DesignRevisionResponse>> Handle(
        GetDesignRevisionsQuery request,
        CancellationToken cancellationToken)
    {
        var designExists = await db.Designs
            .AsNoTracking()
            .AnyAsync(
                x => x.Id == request.DesignId && x.DesignerId == request.DesignerId,
                cancellationToken);

        if (!designExists)
            throw new NotFoundException(ErrorCodes.DesignNotFound);

        var revisions = await db.DesignRevisions
            .AsNoTracking()
            .Where(x => x.DesignId == request.DesignId)
            .OrderBy(x => x.RevisionNumber)
            .ToListAsync(cancellationToken);

        return revisions.Select(DesignMappings.ToResponse).ToList();
    }
}
