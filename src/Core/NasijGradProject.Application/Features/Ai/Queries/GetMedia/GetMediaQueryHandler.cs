using MediatR;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Queries.GetMedia;

public sealed class GetMediaQueryHandler(INasijAiClient client)
    : IRequestHandler<GetMediaQuery, AiMediaContent>
{
    public Task<AiMediaContent> Handle(GetMediaQuery request, CancellationToken cancellationToken) =>
        AiMediaAccess.GetAsync(client, request.Path, request.Query, "proxied", cancellationToken);
}
