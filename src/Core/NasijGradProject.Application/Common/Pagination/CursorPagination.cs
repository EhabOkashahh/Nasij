namespace NasijGradProject.Application.Common.Pagination;

public static class CursorPagination
{
    public const int DefaultLimit = 20;
    public const int MinLimit = 1;
    public const int MaxLimit = 50;

    public static int NormalizeLimit(int? limit) =>
        Math.Clamp(limit ?? DefaultLimit, MinLimit, MaxLimit);
}
