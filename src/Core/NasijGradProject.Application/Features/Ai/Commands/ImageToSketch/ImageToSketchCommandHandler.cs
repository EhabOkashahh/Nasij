using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.ImageToSketch;

public sealed class ImageToSketchCommandHandler(INasijAiClient client)
    : IRequestHandler<ImageToSketchCommand, JsonObject>
{
    public Task<JsonObject> Handle(ImageToSketchCommand request, CancellationToken cancellationToken) =>
        client.ImageToSketchAsync(
            new ImageToSketchInput(
                request.Image,
                request.BackImage,
                request.DetailImage,
                request.Notes,
                // Forced to false until background removal is enabled on purpose.
                // The form field is still accepted so the frontend contract stays stable.
                RemoveBackground: false,
                request.Prompt,
                request.OutputStyle,
                request.Style,
                request.Mode,
                request.AspectRatio),
            cancellationToken);
}
