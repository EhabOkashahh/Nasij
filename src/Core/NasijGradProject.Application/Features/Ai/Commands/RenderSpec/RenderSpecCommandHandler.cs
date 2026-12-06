using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RenderSpec;

public sealed class RenderSpecCommandHandler(INasijAiClient client)
    : IRequestHandler<RenderSpecCommand, JsonObject>
{
    public Task<JsonObject> Handle(RenderSpecCommand request, CancellationToken cancellationToken) =>
        client.RenderAsync(request.Spec, cancellationToken);
}
