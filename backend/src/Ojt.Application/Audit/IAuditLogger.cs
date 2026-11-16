namespace Ojt.Application.Audit;

/// <summary>
/// Ghi nhật ký hệ thống (bảng nhat_ky_he_thong).
/// Không log mật khẩu, token, nội dung file, CCCD đầy đủ (AGENTS.md mục 9).
/// </summary>
public interface IAuditLogger
{
    Task GhiAsync(
        string hanhDong,
        string tenBang,
        string maBanGhi,
        string? moTa = null,
        object? giaTriCu = null,
        object? giaTriMoi = null,
        string? maNguoiDung = null,
        string? ip = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Tiện ích che dữ liệu nhạy cảm trước khi ghi log.</summary>
public static class Mask
{
    public static string? Cccd(string? cccd)
        => string.IsNullOrWhiteSpace(cccd) || cccd.Length < 4
            ? cccd
            : new string('*', cccd.Length - 4) + cccd[^4..];

    public static string? Email(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return email;
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return email[0] + new string('*', Math.Min(4, at - 1)) + email[at..];
    }
}
