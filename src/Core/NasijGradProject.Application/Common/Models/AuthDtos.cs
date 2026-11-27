using NasijGradProject.Domain.Enums;

namespace NasijGradProject.Application.Common.Models;

public sealed record RegisterUserRequest(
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
    int? ProductionCapacityPerMonth);

public sealed record RegisterUserResponse(
    Guid Id,
    string Name,
    string Email,
    Role Role,
    AccountStatus AccountStatus);

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid UserId,
    string Name,
    string Email,
    Role Role);

public sealed record CurrentUserResponse(
    Guid Id,
    string Name,
    string Email,
    string? PhoneNumber,
    AccountStatus AccountStatus,
    Role Role,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc,
    CustomerType? CustomerType,
    string? Preferences,
    string? Specialization,
    string? Bio,
    int? ExperienceYears,
    string? FactoryName,
    string? Country,
    string? City,
    string? Address,
    int? ProductionCapacityPerMonth);
