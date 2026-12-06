using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;

namespace NasijGradProject.Application.Features.Ai.Queries.GetFabricPresets;

public sealed class GetFabricPresetsQueryHandler(INasijAiClient client)
    : IRequestHandler<GetFabricPresetsQuery, JsonObject>
{
    public Task<JsonObject> Handle(GetFabricPresetsQuery request, CancellationToken cancellationToken) =>
        client.GetFabricPresetsAsync(cancellationToken);
}
