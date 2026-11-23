using Ojt.Application.Audit.Dtos;
using Ojt.Application.Common;

namespace Ojt.Application.Audit;

/// <summary>Tra cứu nhật ký hệ thống cho Admin/Giáo vụ (P5.2).</summary>
public interface INhatKyHeThongService
{
    Task<PagedResult<NhatKyHeThongResponse>> DanhSachAsync(
        NhatKyHeThongQuery query,
        CancellationToken cancellationToken = default);

    Task<NhatKyHeThongResponse> ChiTietAsync(string maNhatKy, CancellationToken cancellationToken = default);
}
