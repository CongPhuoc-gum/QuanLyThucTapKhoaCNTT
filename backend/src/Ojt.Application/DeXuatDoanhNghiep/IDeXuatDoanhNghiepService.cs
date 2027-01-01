using Ojt.Application.Common;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;

namespace Ojt.Application.DeXuatDoanhNghiep;

/// <summary>Đề xuất doanh nghiệp (Đợt 1): đề xuất → duyệt → tạo DN → cấp tài khoản HR/Mentor.</summary>
public interface IDeXuatDoanhNghiepService
{
    Task<DeXuatDoanhNghiepResponse> TaoAsync(TaoDeXuatDoanhNghiepRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<DeXuatDoanhNghiepResponse>> DanhSachAsync(DeXuatDoanhNghiepQuery query, CancellationToken cancellationToken = default);

    Task<DeXuatDoanhNghiepResponse> ChiTietAsync(string maDeXuat, CancellationToken cancellationToken = default);

    Task<DeXuatDoanhNghiepResponse> DuyetAsync(string maDeXuat, CancellationToken cancellationToken = default);

    Task<DeXuatDoanhNghiepResponse> TuChoiAsync(string maDeXuat, TuChoiDeXuatDoanhNghiepRequest request, CancellationToken cancellationToken = default);

    Task<TaoDoanhNghiepTuDeXuatResponse> TaoDoanhNghiepAsync(string maDeXuat, CancellationToken cancellationToken = default);

    Task<CapTaiKhoanDeXuatResponse> CapTaiKhoanAsync(string maDeXuat, CancellationToken cancellationToken = default);

    Task<CapTaiKhoanHangLoatResponse> CapTaiKhoanHangLoatAsync(
        CapTaiKhoanHangLoatRequest request, CancellationToken cancellationToken = default);

    Task<DeXuatDoanhNghiepResponse> CapNhatThongTinHrMentorAsync(string maDeXuat, CapNhatThongTinHrMentorRequest request, CancellationToken cancellationToken = default);
}
