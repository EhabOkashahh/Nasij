using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.GeneratePattern;

public sealed class GeneratePatternCommandHandler(INasijAiClient client)
    : IRequestHandler<GeneratePatternCommand, JsonObject>
{
    public Task<JsonObject> Handle(GeneratePatternCommand request, CancellationToken cancellationToken) =>
        client.GeneratePatternAsync(
            new GeneratePatternInput(
                request.Spec,
                request.FrontImageUrl,
                request.BackImageUrl,
                request.Sizes,
                request.BaseSize,
                request.SeamAllowanceCm,
                request.HemAllowanceCm,
                request.FabricWidthCm,
                request.UseAi,
                request.StyleName),
            cancellationToken);
}
