using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.ExportCadSvg;

public sealed class ExportCadSvgCommandHandler(INasijAiClient client)
    : IRequestHandler<ExportCadSvgCommand, AiBinaryResponse>
{
    public Task<AiBinaryResponse> Handle(ExportCadSvgCommand request, CancellationToken cancellationToken) =>
        client.ExportCadSvgAsync(
            new ExportCadSvgInput(
                request.FrontImageUrl,
                request.BackImageUrl,
                request.ImageUrl,
                request.CombinedImageUrl,
                request.View.Trim().ToLowerInvariant(),
                request.OutputStyle?.Trim().ToLowerInvariant(),
                request.JobId),
            cancellationToken);
}
