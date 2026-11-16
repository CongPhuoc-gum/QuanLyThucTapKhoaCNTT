using System.Diagnostics;
using System.Text.Json;
using Ojt.Application.Common;

namespace Ojt.Api.Common;

/// <summary>
/// Ghi lỗi 401/403 theo response envelope chuẩn (AGENTS.md mục 8).
/// Dùng cho các trường hợp mà pipeline authentication/authorization chặn request
/// TRƯỚC khi vào controller — mặc định ASP.NET trả body rỗng.
/// </summary>
public static class ApiErrorWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task WriteAsync(
        HttpContext context,
        int statusCode,
        string message,
        IDictionary<string, string[]>? errors = null)
    {
        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";

        var body = new ApiResponse<object>
        {
            Success = false,
            Data = null,
            Message = message,
            Errors = errors,
            TraceId = Activity.Current?.Id ?? context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
