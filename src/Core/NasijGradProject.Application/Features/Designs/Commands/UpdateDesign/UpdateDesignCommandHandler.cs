using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;

public sealed class UpdateDesignCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateDesignCommand, DesignResponse>
{
    public async Task<DesignResponse> Handle(UpdateDesignCommand request, CancellationToken cancellationToken)
    {
        var spec = new DesignByIdSpec(request.DesignId, request.DesignerId);

        var design = await unitOfWork.GetRepository<Guid, Design>()
            .GetAsync(spec, cancellationToken, changeTracker: true)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        if (!string.IsNullOrWhiteSpace(request.Title))
            design.Title = request.Title.Trim();

        if (request.Description is not null)
            design.Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

        if (request.Status is { } status)
            design.Status = status;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(design, design.Revisions);
    }
}
