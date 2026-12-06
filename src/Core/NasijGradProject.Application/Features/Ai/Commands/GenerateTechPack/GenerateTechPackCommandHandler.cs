using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.GenerateTechPack;

public sealed class GenerateTechPackCommandHandler(INasijAiClient client)
    : IRequestHandler<GenerateTechPackCommand, JsonObject>
{
    public Task<JsonObject> Handle(GenerateTechPackCommand request, CancellationToken cancellationToken) =>
        client.GenerateTechPackAsync(
            new TechPackInput(request.Spec, request.EditorialFlatUrl),
            cancellationToken);
}
