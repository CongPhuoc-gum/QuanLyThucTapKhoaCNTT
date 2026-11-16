namespace Ojt.Application.Common;

public interface ICurrentUser
{
    string MaNguoiDung { get; }
    string Email { get; }
    string VaiTro { get; }
    string? MaSinhVien { get; }
    string? MaGiangVien { get; }
    string? MaDoanhNghiep { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}
