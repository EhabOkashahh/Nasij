using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.RecalculateSize;

public sealed record RecalculateSizeCommand(
    GarmentSpec Spec,
    string GlobalSize,
    string? SizeSystem) : IRequest<JsonObject>;
