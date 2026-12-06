using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesignRevision;

public sealed record GetDesignRevisionQuery(Guid DesignerId, Guid DesignId, Guid RevisionId)
    : IRequest<DesignRevisionResponse>;
