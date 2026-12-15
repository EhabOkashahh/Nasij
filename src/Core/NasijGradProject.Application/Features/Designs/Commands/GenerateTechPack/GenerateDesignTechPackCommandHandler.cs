using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Application.Common.Models.Designs;
using NasijGradProject.Application.Features.Designs.Specifications;
using NasijGradProject.Domain.Contracts;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Designs.Commands.GenerateTechPack;

public sealed class GenerateDesignTechPackCommandHandler(
    IUnitOfWork unitOfWork,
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

        await unitOfWork.GetRepository<Guid, TechPack>()
            .AddAsync(techPack, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return DesignMappings.ToResponse(techPack);
    }

    private async Task<DesignRevision> LoadRevisionAsync(
        GenerateDesignTechPackCommand request,
        CancellationToken cancellationToken)
    {
        var spec = new DesignRevisionByIdSpec(
            request.RevisionId,
            request.DesignId,
            request.DesignerId);

        var revision = await unitOfWork.GetRepository<Guid, DesignRevision>()
            .GetAsync(spec, cancellationToken, changeTracker: true);

        return revision ?? throw new NotFoundException(ErrorCodes.DesignRevisionNotFound);
    }
}
