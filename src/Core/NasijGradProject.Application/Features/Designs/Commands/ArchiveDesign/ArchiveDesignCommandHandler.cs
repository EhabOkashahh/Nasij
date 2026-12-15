using MediatR;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.ArchiveDesign;

public sealed class ArchiveDesignCommandHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<ArchiveDesignCommand, DesignResponse>
{
    public async Task<DesignResponse> Handle(ArchiveDesignCommand request, CancellationToken cancellationToken)
    {
        var spec = new DesignByIdSpec(request.DesignId, request.DesignerId);

        var design = await unitOfWork.GetRepository<Guid, Design>()
            .GetAsync(spec, cancellationToken, changeTracker: true)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        if (design.Status != DesignStatus.Archived)
        {
            design.Status = DesignStatus.Archived;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return DesignMappings.ToResponse(design, design.Revisions);
    }
}
