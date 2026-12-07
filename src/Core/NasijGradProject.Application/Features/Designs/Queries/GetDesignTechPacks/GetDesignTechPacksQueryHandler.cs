using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignTechPacks;

public sealed class GetDesignTechPacksQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignTechPacksQuery, IReadOnlyList<TechPackResponse>>
{
    public async Task<IReadOnlyList<TechPackResponse>> Handle(
        GetDesignTechPacksQuery request,
        CancellationToken cancellationToken)
    {
        var designExists = await unitOfWork.GetRepository<Guid, Design>()
            .ExistsAsync(new DesignOwnershipSpec(request.DesignId, request.DesignerId), cancellationToken);

        if (!designExists)
            throw new NotFoundException(ErrorCodes.DesignNotFound);

        var techPacks = await unitOfWork.GetRepository<Guid, TechPack>()
            .GetAllAsync(new TechPacksByDesignSpec(request.DesignId), cancellationToken);

        return techPacks.Select(DesignMappings.ToResponse).ToList();
    }
}
