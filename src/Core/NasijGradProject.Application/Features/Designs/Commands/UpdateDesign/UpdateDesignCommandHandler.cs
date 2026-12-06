using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.UpdateDesign;

public sealed class UpdateDesignCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateDesignCommand, DesignResponse>
{
    public async Task<DesignResponse> Handle(UpdateDesignCommand request, CancellationToken cancellationToken)
    {
        var design = await db.Designs
            .Include(x => x.Revisions)
            .FirstOrDefaultAsync(x => x.Id == request.DesignId && x.DesignerId == request.DesignerId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.DesignNotFound);

        if (!string.IsNullOrWhiteSpace(request.Title))
            design.Title = request.Title.Trim();

        if (request.Description is not null)
            design.Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim();

        if (request.Status is { } status)
            design.Status = status;

        await db.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(design, design.Revisions);
    }
}
