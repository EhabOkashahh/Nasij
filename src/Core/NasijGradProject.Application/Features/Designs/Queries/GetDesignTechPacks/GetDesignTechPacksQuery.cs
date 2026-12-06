using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignTechPacks;

public sealed record GetDesignTechPacksQuery(Guid DesignerId, Guid DesignId)
    : IRequest<IReadOnlyList<TechPackResponse>>;
