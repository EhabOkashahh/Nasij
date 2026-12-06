using System.Text.Json.Nodes;
using MediatR;

namespace NasijGradProject.Application.Features.Ai.Queries.GetFabricPresets;

public sealed record GetFabricPresetsQuery : IRequest<JsonObject>;
