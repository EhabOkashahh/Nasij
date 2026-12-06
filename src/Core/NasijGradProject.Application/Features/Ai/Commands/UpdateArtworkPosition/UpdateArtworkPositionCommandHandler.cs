using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.UpdateArtworkPosition;

public sealed class UpdateArtworkPositionCommandHandler(INasijAiClient client)
    : IRequestHandler<UpdateArtworkPositionCommand, JsonObject>
{
    public Task<JsonObject> Handle(UpdateArtworkPositionCommand request, CancellationToken cancellationToken) =>
        client.UpdateArtworkPositionAsync(
            new UpdateArtworkPositionInput(
                request.Spec,
                request.ArtworkId,
                request.XPct,
                request.YPct,
                request.WidthCm,
                request.HeightCm,
                request.OffsetFromNeckCm),
            cancellationToken);
}
