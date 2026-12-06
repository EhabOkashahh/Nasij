using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.UploadArtwork;

public sealed class UploadArtworkCommandHandler(INasijAiClient client)
    : IRequestHandler<UploadArtworkCommand, JsonObject>
{
    public Task<JsonObject> Handle(UploadArtworkCommand request, CancellationToken cancellationToken) =>
        client.UploadArtworkAsync(
            new UploadArtworkInput(
                request.Image,
                request.Name,
                request.Zone,
                request.Technique,
                request.WidthCm,
                request.HeightCm,
                request.OffsetFromNeckCm,
                request.ColorCount,
                request.RemoveBg),
            cancellationToken);
}
