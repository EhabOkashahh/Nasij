namespace NasijGradProject.Application.Common.Models;

public class ErrorResponse
{
    public int StatusCode { get; set; }
    public string Code { get; set; } = null!;
    public string ErrorMessage { get; set; } = null!;

    /// <summary>Optional upstream detail, only populated for AI proxy errors.</summary>
    public string? Detail { get; set; }
}
