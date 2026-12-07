using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevision;

public sealed class GetDesignRevisionQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignRevisionQuery, DesignRevisionResponse>
{
    public async Task<DesignRevisionResponse> Handle(
        GetDesignRevisionQuery request,
        CancellationToken cancellationToken)
    {
        var spec = new DesignRevisionByIdSpec(
            request.RevisionId,
            request.DesignId,
            request.DesignerId);

        var revision = await unitOfWork.GetRepository<Guid, DesignRevision>()
            .GetAsync(spec, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);

        return DesignMappings.ToResponse(revision);
    }
}
