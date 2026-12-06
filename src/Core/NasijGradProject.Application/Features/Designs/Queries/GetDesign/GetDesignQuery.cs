using MediatR;
using NasijGradProject.Application.Common.Models.Designs;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesign;

public sealed record GetDesignQuery(Guid DesignerId, Guid DesignId) : IRequest<DesignDetailResponse>;
