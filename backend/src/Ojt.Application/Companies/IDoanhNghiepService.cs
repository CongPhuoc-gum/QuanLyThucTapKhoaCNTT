using Ojt.Application.Companies.Dtos;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;

namespace Ojt.Application.Companies;

/// <summary>Tra cứu doanh nghiệp dùng chung + quản lý vòng đời DN (Đợt 1).</summary>
public interface IDoanhNghiepService
{
    Task<List<DoanhNghiepLookupResponse>> DanhSachAsync(
        string? tuKhoa,
        CancellationToken cancellationToken = default);

    /// <summary>Danh sách DN kèm email liên hệ & cờ có đề xuất HR/Mentor cho thao tác hàng loạt.</summary>
    Task<List<DoanhNghiepDeGuiMailResponse>> DanhSachDeGuiMailAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Ngừng hợp tác: chặn khi còn phiên đang thực tập; khóa toàn bộ tài khoản nhân viên DN.</summary>
    Task NgungHopTacAsync(string maDoanhNghiep, CancellationToken cancellationToken = default);

    /// <summary>Thống kê hoạt động của từng doanh nghiệp trong một đợt (bài/hồ sơ/phiên/điểm DN trung bình).</summary>
    Task<ThongKeDnTheoDotResponse> ThongKeTheoDotAsync(string maDot, CancellationToken cancellationToken = default);

    /// <summary>HR/CaHai của đúng DN tự thêm nhân viên DN mới (gửi 1 mail tài khoản).</summary>
    Task<ThemNhanVienDnResponse> ThemNhanVienAsync(
        string maDoanhNghiep,
        ThemNhanVienDnRequest request,
        CancellationToken cancellationToken = default);
}
