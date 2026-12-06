using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.UpdateArtworkPosition;

public sealed record UpdateArtworkPositionCommand(
    GarmentSpec Spec,
    string ArtworkId,
    double XPct,
    double YPct,
    double? WidthCm,
    double? HeightCm,
    double? OffsetFromNeckCm) : IRequest<JsonObject>;
