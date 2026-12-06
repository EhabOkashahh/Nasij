using MediatR;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesigns;

public sealed record GetDesignsQuery(
    Guid DesignerId,
    string? Search,
    DesignStatus? Status,
    int PageIndex = 1,
    int PageSize = 20) : IRequest<PaginatedResponse<DesignResponse>>;
