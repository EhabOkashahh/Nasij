using MediatR;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;

namespace NasijGradProject.Application.Features.Designs.Queries.GetDesigns;

public sealed class GetDesignsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetDesignsQuery, PaginatedResponse<DesignResponse>>
{
    public async Task<PaginatedResponse<DesignResponse>> Handle(
        GetDesignsQuery request,
        CancellationToken cancellationToken)
    {
        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var spec = new DesignsByDesignerSpec(
            request.DesignerId,
            request.Status,
            request.Search,
            pageIndex,
            pageSize);

        var repository = unitOfWork.GetRepository<Guid, Design>();

        // Count uses the filter only; the page window never changes the total.
        var total = await repository.GetCountAsync(spec, cancellationToken);

        var designs = await repository.GetAllAsync(spec, cancellationToken);

        var data = designs
            .Select(design => DesignMappings.ToResponse(design, design.Revisions))
            .ToList();

        return new PaginatedResponse<DesignResponse>(pageIndex, pageSize, total, data);
    }
}
