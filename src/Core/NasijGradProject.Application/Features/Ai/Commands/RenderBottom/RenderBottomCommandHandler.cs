using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderBottom;

public sealed class RenderBottomCommandHandler(INasijAiClient client)
    : IRequestHandler<RenderBottomCommand, JsonObject>
{
    public Task<JsonObject> Handle(RenderBottomCommand request, CancellationToken cancellationToken)
    {
        if (!AiJson.TryParseSpec(request.BottomSpecJson, out var spec, out var error))
            throw new ValidationException([new ValidationFailure("bottomSpec", error!)]);

        return client.RenderBottomAsync(
            new RenderBottomInput(spec!, request.Image, request.Notes),
            cancellationToken);
    }
}
