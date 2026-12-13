using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Đơn SV (Đợt 2B): đổi chỗ / làm thêm DN thứ 2 — SV tạo, Trưởng bộ môn/Trưởng khoa/Admin duyệt.</summary>
public interface IDonSvService
{
    Task<DonSvResponse> TaoAsync(TaoDonSvRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<DonSvResponse>> DanhSachAsync(DonSvQuery query, CancellationToken cancellationToken = default);

    Task<DonSvResponse> ChiTietAsync(string maDon, CancellationToken cancellationToken = default);

    Task<DonSvResponse> DuyetAsync(string maDon, CancellationToken cancellationToken = default);

    Task<DonSvResponse> TuChoiAsync(string maDon, TuChoiDonSvRequest request, CancellationToken cancellationToken = default);
}
