using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.EstimateFabric;

public sealed class EstimateFabricCommandHandler(INasijAiClient client)
    : IRequestHandler<EstimateFabricCommand, JsonObject>
{
    public Task<JsonObject> Handle(EstimateFabricCommand request, CancellationToken cancellationToken) =>
        client.EstimateFabricAsync(request.Spec, cancellationToken);
}
