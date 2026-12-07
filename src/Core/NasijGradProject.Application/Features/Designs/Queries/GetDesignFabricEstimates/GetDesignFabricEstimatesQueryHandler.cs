using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignFabricEstimates;

public sealed class GetDesignFabricEstimatesQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignFabricEstimatesQuery, IReadOnlyList<FabricEstimateResponse>>
{
    public async Task<IReadOnlyList<FabricEstimateResponse>> Handle(
        GetDesignFabricEstimatesQuery request,
        CancellationToken cancellationToken)
    {
        var designExists = await unitOfWork.GetRepository<Guid, Design>()
            .ExistsAsync(new DesignOwnershipSpec(request.DesignId, request.DesignerId), cancellationToken);

        if (!designExists)
            throw new NotFoundException(ErrorCodes.DesignNotFound);

        var estimates = await unitOfWork.GetRepository<Guid, FabricEstimate>()
            .GetAllAsync(new FabricEstimatesByDesignSpec(request.DesignId), cancellationToken);

        return estimates.Select(DesignMappings.ToResponse).ToList();
    }
}
