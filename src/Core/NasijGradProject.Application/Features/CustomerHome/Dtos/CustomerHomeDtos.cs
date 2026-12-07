namespace NasijGradProject.Application.Features.CustomerHome.Dtos;

public sealed record CustomerHomeResponse(
    int UnreadNotificationCount,
    IReadOnlyList<FeaturedGarmentDto> FeaturedGarments,
    ContinueProjectDto? ContinueProject,
    IReadOnlyList<DesignerCardDto> Designers,
    IReadOnlyList<CategoryCardDto> Categories,
    IReadOnlyList<CreationCardDto> Creations);

public sealed record FeaturedGarmentDto(
    string Id,
    string Title,
    string ImageUrl,
    string CategoryId,
    string? RotationAssetUrl);

public sealed record ContinueProjectDto(
    string RequestId,
    string Title,
    string ThumbnailUrl,
    string MilestoneLabel,
    DateTime UpdatedAtUtc);

public sealed record DesignerCardDto(
    string Id,
    string DisplayName,
    string? PortraitUrl,
    IReadOnlyList<string> Specialties,
    double? RatingAverage,
    int ReviewCount);

public sealed record CategoryCardDto(
    string Id,
    string Label,
    string ImageUrl);

public sealed record CreationCardDto(
    string Id,
    string Title,
    string CoverUrl,
    string DesignerId,
    string DesignerName);
