using Ojt.Application.Common;
using Ojt.Application.Scoring.Dtos;

namespace Ojt.Application.Scoring;

/// <summary>Doanh nghiệp (mentor) chấm điểm quá trình thực tập (P4.2).</summary>
public interface IDanhGiaThucTapService
{
    Task<PagedResult<DanhGiaThucTapResponse>> DanhSachAsync(DanhGiaQuery query, CancellationToken cancellationToken = default);

    Task<DanhGiaThucTapResponse> ChiTietAsync(string maDanhGia, CancellationToken cancellationToken = default);

    Task<DanhGiaThucTapResponse> ChamAsync(ChamDiemRequest request, CancellationToken cancellationToken = default);

    Task<DanhGiaThucTapResponse> SuaAsync(string maDanhGia, SuaDiemRequest request, CancellationToken cancellationToken = default);

    Task<DanhGiaThucTapResponse> XacNhanAsync(string maDanhGia, XacNhanDanhGiaRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maDanhGia, CancellationToken cancellationToken = default);
}

/// <summary>Giảng viên hướng dẫn chấm điểm sản phẩm/báo cáo (P4.3).</summary>
public interface IDanhGiaSanPhamService
{
    Task<PagedResult<DanhGiaSanPhamResponse>> DanhSachAsync(DanhGiaQuery query, CancellationToken cancellationToken = default);

    Task<DanhGiaSanPhamResponse> ChiTietAsync(string maDanhGia, CancellationToken cancellationToken = default);

    Task<DanhGiaSanPhamResponse> ChamAsync(ChamDiemRequest request, CancellationToken cancellationToken = default);

    Task<DanhGiaSanPhamResponse> SuaAsync(string maDanhGia, SuaDiemRequest request, CancellationToken cancellationToken = default);

    Task<DanhGiaSanPhamResponse> XacNhanAsync(string maDanhGia, XacNhanDanhGiaRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maDanhGia, CancellationToken cancellationToken = default);
}
