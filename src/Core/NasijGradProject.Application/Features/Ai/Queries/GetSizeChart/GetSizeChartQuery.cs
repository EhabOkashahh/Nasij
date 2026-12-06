using System.Text.Json.Nodes;
using MediatR;

namespace NasijGradProject.Application.Features.Ai.Queries.GetSizeChart;

public sealed record GetSizeChartQuery : IRequest<JsonObject>;
