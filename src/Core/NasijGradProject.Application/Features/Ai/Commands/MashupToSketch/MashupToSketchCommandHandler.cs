using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.MashupToSketch;

public sealed class MashupToSketchCommandHandler(INasijAiClient client)
    : IRequestHandler<MashupToSketchCommand, JsonObject>
{
    public Task<JsonObject> Handle(MashupToSketchCommand request, CancellationToken cancellationToken) =>
        client.MashupToSketchAsync(
            new MashupToSketchInput(request.Images, request.DesignBrief),
            cancellationToken);
}
