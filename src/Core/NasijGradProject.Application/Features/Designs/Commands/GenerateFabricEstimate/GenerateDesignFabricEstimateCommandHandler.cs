using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;

public sealed class GenerateDesignFabricEstimateCommandHandler(
    IApplicationDbContext db,
    INasijAiClient client)
    : IRequestHandler<GenerateDesignFabricEstimateCommand, FabricEstimateResponse>
{
    public async Task<FabricEstimateResponse> Handle(
        GenerateDesignFabricEstimateCommand request,
        CancellationToken cancellationToken)
    {
        var revision = await db.DesignRevisions
            .Include(x => x.Design)
            .FirstOrDefaultAsync(
                x => x.Id == request.RevisionId &&
                     x.DesignId == request.DesignId &&
                     x.Design.DesignerId == request.DesignerId,
                cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);

        if (revision.Design.Status == DesignStatus.Archived)
            throw new ConflictException(ErrorCodes.DesignArchived);

        var spec = DesignSpec.Deserialize(revision.SpecJson);
        var response = await client.EstimateFabricAsync(spec, cancellationToken);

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

        db.FabricEstimates.Add(estimate);
        await db.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(estimate);
    }
}
