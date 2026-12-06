namespace NasijGradProject.Application.Common.Interfaces;

public class NasijAiOptions
{
    public string BaseUrl { get; set; } = "https://nasijmain.onrender.com";
    public string? ApiKey { get; set; }
    public string ApiKeyHeader { get; set; } = "X-API-Key";
    public int ImageTimeoutSeconds { get; set; } = 300;
    public int GenerationTimeoutSeconds { get; set; } = 300;
    public long MaxImageBytes { get; set; } = 10 * 1024 * 1024;
}
