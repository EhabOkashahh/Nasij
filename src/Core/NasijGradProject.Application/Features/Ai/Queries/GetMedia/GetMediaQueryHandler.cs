using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;
using NasijGradProject.Domain.Exceptions;

namespace NasijGradProject.Application.Features.Ai.Queries.GetMedia;

public sealed class GetMediaQueryHandler(INasijAiClient client)
    : IRequestHandler<GetMediaQuery, AiMediaContent>
{
    private const long MaxMediaBytes = 32L * 1024 * 1024;

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/webp",
        "image/svg+xml",
        "text/html",
        "application/pdf"
    };

    public async Task<AiMediaContent> Handle(GetMediaQuery request, CancellationToken cancellationToken)
    {
        if (!AiMediaUrls.IsAllowedMediaPath(request.Path))
            throw new AiBadRequestException("Only generated assets under 'outputs/' can be proxied.");

        var media = await client.GetMediaAsync(request.Path, request.Query, cancellationToken);

        if (media.Content.LongLength > MaxMediaBytes)
            throw new AiServiceUnavailableException("upstream asset is larger than the 32 MB proxy limit");

        if (!AllowedContentTypes.Contains(media.ContentType))
            throw new AiServiceUnavailableException(
                $"upstream returned an unsupported media type '{media.ContentType}'");

        return media;
    }
}
