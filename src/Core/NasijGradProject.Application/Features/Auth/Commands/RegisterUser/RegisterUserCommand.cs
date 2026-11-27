using MediatR;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Features.Auth.Commands.RegisterUser;

public sealed record RegisterUserCommand(
    string Name,
    string Email,
    string? PhoneNumber,
    string Password,
    string ConfirmPassword,
    Role Role,
    CustomerType? CustomerType,
    string? Preferences,
    string? Specialization,
    string? Bio,
    int? ExperienceYears,
    string? FactoryName,
    string? Country,
    string? City,
    string? Address,
    int? ProductionCapacityPerMonth) : IRequest<RegisterUserResponse>;
