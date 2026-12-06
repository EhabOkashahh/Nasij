using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RecalculateSize;

public sealed class RecalculateSizeCommandHandler(INasijAiClient client)
    : IRequestHandler<RecalculateSizeCommand, JsonObject>
{
    public Task<JsonObject> Handle(RecalculateSizeCommand request, CancellationToken cancellationToken) =>
        client.RecalculateSizeAsync(
            new RecalculateSizeInput(
                request.Spec,
                request.GlobalSize.Trim().ToUpperInvariant(),
                request.SizeSystem?.Trim().ToUpperInvariant()),
            cancellationToken);
}
