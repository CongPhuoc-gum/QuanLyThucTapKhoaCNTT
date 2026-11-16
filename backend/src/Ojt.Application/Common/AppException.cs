namespace Ojt.Application.Common;

/// <summary>
/// Lỗi nghiệp vụ có mã HTTP xác định. Middleware sẽ map thành response envelope.
/// </summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public IDictionary<string, string[]>? Errors { get; }

    public AppException(string message, int statusCode = 400, IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }

    public static AppException Unauthorized(string message = "Email hoặc mật khẩu không đúng.")
        => new(message, 401);

    public static AppException Forbidden(string message = "Bạn không có quyền thực hiện thao tác này.")
        => new(message, 403);

    /// <summary>Truy cập chéo dữ liệu: trả 404 thay vì 403 (AGENTS.md mục 7).</summary>
    public static AppException NotFound(string message = "Không tìm thấy dữ liệu.")
        => new(message, 404);

    public static AppException Conflict(string message)
        => new(message, 409);

    public static AppException Locked(string message)
        => new(message, 423);
}
