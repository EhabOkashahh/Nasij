using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Queries.DownloadMedia;

public sealed class DownloadMediaQueryHandler(INasijAiClient client)
    : IRequestHandler<DownloadMediaQuery, AiDownload>
{
    public async Task<AiDownload> Handle(DownloadMediaQuery request, CancellationToken cancellationToken)
    {
        var media = await AiMediaAccess.GetAsync(
            client,
            request.Path,
            request.Query,
            "downloaded",
            cancellationToken);

        return new AiDownload(media.Content, media.ContentType, MediaFileNames.FromPath(request.Path, media.ContentType));
    }
}
