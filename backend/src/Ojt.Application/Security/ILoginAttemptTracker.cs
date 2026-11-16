namespace Ojt.Application.Security;

/// <summary>
/// Đếm số lần sai mật khẩu (không lưu trong DB — AGENTS.md mục 7 / P1.8).
/// Triển khai MVP: bộ nhớ tiến trình; production thay bằng Redis.
/// </summary>
public interface ILoginAttemptTracker
{
    /// <summary>Đang bị khóa tạm do sai quá số lần cho phép?</summary>
    bool DangBiKhoa(string khoa, out TimeSpan conLai);

    /// <summary>Ghi nhận 1 lần sai, trả về tổng số lần sai trong cửa sổ hiện tại.</summary>
    int GhiNhanSai(string khoa);

    /// <summary>Xóa bộ đếm sau khi đăng nhập thành công.</summary>
    void Reset(string khoa);
}
