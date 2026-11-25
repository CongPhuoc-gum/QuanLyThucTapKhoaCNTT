using System.Text.Json;

namespace Ojt.Infrastructure.Audit;

/// <summary>
/// Cấu hình serialize dùng chung cho cột JSONB của nhật ký hệ thống.
/// Giữ tiếng Việt ở dạng đọc được thay vì escape \uXXXX.
/// </summary>
internal static class AuditJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
