using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;

public sealed class GenerateDesignTechPackCommandHandler(
    IApplicationDbContext db,
    INasijAiClient client)
    : IRequestHandler<GenerateDesignTechPackCommand, TechPackResponse>
{
    public async Task<TechPackResponse> Handle(
        GenerateDesignTechPackCommand request,
        CancellationToken cancellationToken)
    {
        var revision = await LoadRevisionAsync(request, cancellationToken);

        if (revision.Design.Status == DesignStatus.Archived)
            throw new ConflictException(ErrorCodes.DesignArchived);

        var spec = DesignSpec.Deserialize(revision.SpecJson);
        var editorialFlatUrl = string.IsNullOrWhiteSpace(request.EditorialFlatUrl)
            ? revision.FrontEditorialFlatUrl
            : request.EditorialFlatUrl;

        var response = await client.GenerateTechPackAsync(
            new TechPackInput(spec, editorialFlatUrl),
            cancellationToken);

        var techPack = new TechPack
        {
            DesignRevisionId = revision.Id,
            DesignRevision = revision,
            StyleId = DesignJson.String(response, "styleId", "style_id"),
            Status = DesignJson.String(response, "status", "Status") ?? "ok",
            HtmlUrl = DesignJson.String(response, "htmlUrl", "html_url"),
            PdfUrl = DesignJson.String(response, "pdfUrl", "pdf_url"),
            SvgUrl = DesignJson.String(response, "svgUrl", "svg_url"),
            ImageUrl = DesignJson.String(response, "imageUrl", "image_url"),
            ResponseJson = response.ToJsonString()
        };

        db.TechPacks.Add(techPack);
        await db.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(techPack);
    }

    private async Task<DesignRevision> LoadRevisionAsync(
        GenerateDesignTechPackCommand request,
        CancellationToken cancellationToken)
    {
        var revision = await db.DesignRevisions
            .Include(x => x.Design)
            .FirstOrDefaultAsync(
                x => x.Id == request.RevisionId &&
                     x.DesignId == request.DesignId &&
                     x.Design.DesignerId == request.DesignerId,
                cancellationToken);

        return revision ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);
    }
}
