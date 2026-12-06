using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateFabricEstimate;

public sealed record GenerateDesignFabricEstimateCommand(
    Guid DesignerId,
    Guid DesignId,
    Guid RevisionId) : IRequest<FabricEstimateResponse>;
