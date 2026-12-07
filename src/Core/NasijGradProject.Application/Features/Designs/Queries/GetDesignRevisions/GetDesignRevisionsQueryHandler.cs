using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevisions;

public sealed class GetDesignRevisionsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignRevisionsQuery, IReadOnlyList<DesignRevisionResponse>>
{
    public async Task<IReadOnlyList<DesignRevisionResponse>> Handle(
        GetDesignRevisionsQuery request,
        CancellationToken cancellationToken)
    {
        var designExists = await unitOfWork.GetRepository<Guid, Design>()
            .ExistsAsync(new DesignOwnershipSpec(request.DesignId, request.DesignerId), cancellationToken);

        if (!designExists)
            throw new NotFoundException(ErrorCodes.DesignNotFound);

        var revisions = await unitOfWork.GetRepository<Guid, DesignRevision>()
            .GetAllAsync(new RevisionsByDesignSpec(request.DesignId), cancellationToken);

        return revisions.Select(DesignMappings.ToResponse).ToList();
    }
}
