using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Interfaces;

namespace NasijGradProject.Application.Features.Ai.Queries.GetSizeChart;

public sealed class GetSizeChartQueryHandler(INasijAiClient client)
    : IRequestHandler<GetSizeChartQuery, JsonObject>
{
    public Task<JsonObject> Handle(GetSizeChartQuery request, CancellationToken cancellationToken) =>
        client.GetSizeChartAsync(cancellationToken);
}
