namespace Ojt.Application.Common;

/// <summary>Thông tin người dùng lấy từ JWT của request hiện tại.</summary>
public interface ICurrentUser
{
    string? MaNguoiDung { get; }
    string? Email { get; }
    string? VaiTro { get; }
    string? MaSinhVien { get; }
    string? MaGiangVien { get; }
    string? MaDoanhNghiep { get; }
    string? IpAddress { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string vaiTro);
}
