using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.EditorialFlat;

public sealed record EditorialFlatCommand(
    GarmentSpec Spec,
    string? Instruction,
    string? BaseImageUrl) : IRequest<JsonObject>;
