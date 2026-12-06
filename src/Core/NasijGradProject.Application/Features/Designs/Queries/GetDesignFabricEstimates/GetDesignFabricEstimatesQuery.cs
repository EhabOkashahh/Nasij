using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignFabricEstimates;

public sealed record GetDesignFabricEstimatesQuery(Guid DesignerId, Guid DesignId)
    : IRequest<IReadOnlyList<FabricEstimateResponse>>;
