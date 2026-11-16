using System.Diagnostics;
using System.Text.Json;
using FluentValidation;
using Ojt.Application.Common;

namespace Ojt.Api.Middleware;

/// <summary>
/// Bắt mọi exception và trả response envelope thống nhất:
/// { success, data, message, errors, traceId }
/// </summary>
public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await XuLyAsync(context, ex);
        }
    }

    private async Task XuLyAsync(HttpContext context, Exception ex)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        var status = ex switch
        {
            AppException app => app.StatusCode,
            ValidationException => StatusCodes.Status422UnprocessableEntity,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            BadHttpRequestException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };

        var message = ex switch
        {
            AppException app => app.Message,
            ValidationException => "Dữ liệu không hợp lệ.",
            UnauthorizedAccessException => "Bạn chưa đăng nhập hoặc phiên đã hết hạn.",
            BadHttpRequestException => "Yêu cầu không hợp lệ.",
            KeyNotFoundException => "Không tìm thấy dữ liệu.",
            _ => "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."
        };

        IDictionary<string, string[]>? errors = null;

        if (ex is ValidationException validation)
        {
            errors = validation.Errors
                .GroupBy(e => string.IsNullOrWhiteSpace(e.PropertyName) ? "chung" : e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }
        else if (ex is AppException { Errors: not null } appEx)
        {
            errors = appEx.Errors;
        }

        if (status >= 500)
            _logger.LogError(ex, "Lỗi hệ thống tại {Path}: {Message}", context.Request.Path, ex.Message);
        else
            _logger.LogWarning("Lỗi {Status} tại {Path}: {Message}", status, context.Request.Path, ex.Message);

        if (context.Response.HasStarted) return;

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json; charset=utf-8";

        var body = new ApiResponse<object>
        {
            Success = false,
            Data = null,
            Message = message,
            Errors = errors,
            TraceId = traceId
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}
