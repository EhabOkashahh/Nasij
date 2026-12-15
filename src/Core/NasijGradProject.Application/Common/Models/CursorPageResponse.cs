namespace NasijGradProject.Application.Common.Models;

public sealed record CursorPageResponse<T>(IReadOnlyList<T> Items, string? NextCursor);
