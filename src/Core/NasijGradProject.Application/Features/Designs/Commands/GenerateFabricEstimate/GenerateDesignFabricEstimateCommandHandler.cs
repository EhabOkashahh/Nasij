using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;

public sealed class GenerateDesignFabricEstimateCommandHandler(
    IUnitOfWork unitOfWork,
    INasijAiClient client)
    : IRequestHandler<GenerateDesignFabricEstimateCommand, FabricEstimateResponse>
{
    public async Task<FabricEstimateResponse> Handle(
        GenerateDesignFabricEstimateCommand request,
        CancellationToken cancellationToken)
    {
        var spec = new DesignRevisionByIdSpec(
            request.RevisionId,
            request.DesignId,
            request.DesignerId);

        var revision = await unitOfWork.GetRepository<Guid, DesignRevision>()
            .GetAsync(spec, cancellationToken, changeTracker: true)
            ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);

        if (revision.Design.Status == DesignStatus.Archived)
            throw new ConflictException(ErrorCodes.DesignArchived);

        var specInput = DesignSpec.Deserialize(revision.SpecJson);
        var response = await client.EstimateFabricAsync(specInput, cancellationToken);

        var estimate = new FabricEstimate
        {
            DesignRevisionId = revision.Id,
            DesignRevision = revision,
            NetMeters = DesignJson.Double(response, "netMeters", "net_meters") ?? 0,
            WastagePercent = DesignJson.Double(response, "wastagePercent", "wastage_percent") ?? 0,
            TotalMeters = DesignJson.Double(response, "totalMeters", "total_meters") ?? 0,
            EstimatedWeightG = DesignJson.Double(response, "estimatedWeightG", "estimated_weight_g") ?? 0,
            FabricWidthCm = DesignJson.Double(response, "fabricWidthCm", "fabric_width_cm"),
            FabricGsm = DesignJson.Double(response, "fabricGsm", "fabric_gsm"),
            ResponseJson = response.ToJsonString()
        };

        await unitOfWork.GetRepository<Guid, FabricEstimate>()
            .AddAsync(estimate, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(estimate);
    }
}
