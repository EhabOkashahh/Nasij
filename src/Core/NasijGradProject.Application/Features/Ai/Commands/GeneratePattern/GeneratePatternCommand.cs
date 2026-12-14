using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.GeneratePattern;

public sealed record GeneratePatternCommand(
    GarmentSpec? Spec,
    string? FrontImageUrl,
    string? BackImageUrl,
    IReadOnlyList<string> Sizes,
    string BaseSize,
    double SeamAllowanceCm,
    double HemAllowanceCm,
    double FabricWidthCm,
    bool UseAi,
    string? StyleName) : IRequest<JsonObject>;
