using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.SketchToSketch;

public sealed class SketchToSketchCommandHandler(INasijAiClient client)
    : IRequestHandler<SketchToSketchCommand, JsonObject>
{
    public Task<JsonObject> Handle(SketchToSketchCommand request, CancellationToken cancellationToken)
    {
        GarmentSpec? spec = null;

        if (!string.IsNullOrWhiteSpace(request.SpecJson))
        {
            if (!AiJson.TryParseSpec(request.SpecJson, out spec, out var error))
                throw new ValidationException([new ValidationFailure("spec", error!)]);
        }

        return client.SketchToSketchAsync(
            new SketchToSketchInput(
                spec,
                request.Instruction,
                request.FrontFile,
                request.BackFile,
                request.CurrentFrontPng,
                request.CurrentBackPng,
                request.RefImage,
                request.SourceFrontUrl,
                request.SourceBackUrl,
                request.AutoRender,
                request.Views,
                request.Overlay),
            cancellationToken);
    }
}
