using System.Text;
using System.Text.Json;

namespace NasijGradProject.Application.Common.Pagination;

public static class CursorToken
{
    public static string Encode<T>(T payload)
    {
        var json = JsonSerializer.Serialize(payload);
        return Base64UrlEncode(Encoding.UTF8.GetBytes(json));
    }

    public static bool TryDecode<T>(string? cursor, out T? payload)
    {
        payload = default;
        if (string.IsNullOrWhiteSpace(cursor))
            return false;

        try
        {
            var bytes = Base64UrlDecode(cursor);
            payload = JsonSerializer.Deserialize<T>(Encoding.UTF8.GetString(bytes));
            return payload is not null;
        }
        catch
        {
            payload = default;
            return false;
        }
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }

        return Convert.FromBase64String(padded);
    }
}
