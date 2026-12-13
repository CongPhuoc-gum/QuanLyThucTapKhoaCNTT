using Ojt.Application.Companies.Dtos;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;

namespace Ojt.Application.Companies;

/// <summary>Tra cứu doanh nghiệp dùng chung + quản lý vòng đời DN (Đợt 1).</summary>
public interface IDoanhNghiepService
{
    Task<List<DoanhNghiepLookupResponse>> DanhSachAsync(
        string? tuKhoa,
        CancellationToken cancellationToken = default);

    /// <summary>Ngừng hợp tác: chặn khi còn phiên đang thực tập; khóa toàn bộ tài khoản nhân viên DN.</summary>
    Task NgungHopTacAsync(string maDoanhNghiep, CancellationToken cancellationToken = default);

    /// <summary>HR/CaHai của đúng DN tự thêm nhân viên DN mới (gửi 1 mail tài khoản).</summary>
    Task<ThemNhanVienDnResponse> ThemNhanVienAsync(
        string maDoanhNghiep,
        ThemNhanVienDnRequest request,
        CancellationToken cancellationToken = default);
}
