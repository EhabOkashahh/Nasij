using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesign;

public sealed class GetDesignQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignQuery, DesignDetailResponse>
{
    public async Task<DesignDetailResponse> Handle(
        GetDesignQuery request,
        CancellationToken cancellationToken)
    {
        var spec = new DesignByIdSpec(request.DesignId, request.DesignerId);

        var design = await unitOfWork.GetRepository<Guid, Design>()
            .GetAsync(spec, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        return DesignMappings.ToDetail(design, design.Revisions);
    }
}
