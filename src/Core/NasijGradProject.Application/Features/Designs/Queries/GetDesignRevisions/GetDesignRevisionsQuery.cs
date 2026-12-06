using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevisions;

public sealed record GetDesignRevisionsQuery(Guid DesignerId, Guid DesignId)
    : IRequest<IReadOnlyList<DesignRevisionResponse>>;
