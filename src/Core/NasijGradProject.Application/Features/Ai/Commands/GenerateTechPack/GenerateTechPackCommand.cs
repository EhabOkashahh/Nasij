using System.Text.Json.Nodes;
using MediatR;
using NasijGradProject.Application.Common.Models.Ai;

namespace NasijGradProject.Application.Features.Ai.Commands.GenerateTechPack;

public sealed record GenerateTechPackCommand(
    GarmentSpec Spec,
    string? EditorialFlatUrl = null) : IRequest<JsonObject>;
