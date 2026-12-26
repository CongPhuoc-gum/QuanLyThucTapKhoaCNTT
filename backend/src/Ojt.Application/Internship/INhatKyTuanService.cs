using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Nhật ký tuần: SV nộp, mentor duyệt, GV duyệt thay/đánh giá (P3.2 – P3.3).</summary>
public interface INhatKyTuanService
{
    Task<PagedResult<NhatKyTuanResponse>> DanhSachAsync(NhatKyTuanQuery query, CancellationToken cancellationToken = default);
    Task<NhatKyTuanResponse> ChiTietAsync(string maNhatKy, CancellationToken cancellationToken = default);
    Task<NhatKyTuanResponse> TaoAsync(TaoNhatKyTuanRequest request, CancellationToken cancellationToken = default);
    Task<NhatKyTuanResponse> SuaAsync(string maNhatKy, SuaNhatKyTuanRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maNhatKy, CancellationToken cancellationToken = default);
    Task<NhatKyTuanResponse> UploadFileAsync(string maNhatKy, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default);
    Task<FileNhatKyResult> LayFileAsync(string maNhatKy, CancellationToken cancellationToken = default);

    /// <summary>Mentor tại doanh nghiệp duyệt (bước 1).</summary>
    Task<NhatKyTuanResponse> DuyetAsync(string maNhatKy, DuyetNhatKyRequest request, CancellationToken cancellationToken = default);

    /// <summary>GVHD duyệt thay mentor khi quá hạn (bước 1 thay thế).</summary>
    Task<NhatKyTuanResponse> DuyetThayAsync(string maNhatKy, DuyetThayNhatKyRequest request, CancellationToken cancellationToken = default);

    /// <summary>GVHD đánh giá tổng hợp sau khi mentor duyệt (không duyệt lại).</summary>
    Task<NhatKyTuanResponse> DanhGiaAsync(string maNhatKy, DanhGiaGiangVienRequest request, CancellationToken cancellationToken = default);
}
