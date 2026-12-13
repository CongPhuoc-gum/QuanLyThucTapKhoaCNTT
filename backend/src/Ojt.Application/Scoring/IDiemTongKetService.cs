using Ojt.Application.Common;
using Ojt.Application.Scoring.Dtos;

namespace Ojt.Application.Scoring;

/// <summary>
/// Điểm tổng kết: giảng viên chốt/ghi đè, giáo vụ khóa công bố, dashboard & xuất CSV (P4.4–P4.5).
/// </summary>
public interface IDiemTongKetService
{
    Task<PagedResult<DiemTongKetResponse>> DanhSachAsync(DiemTongKetQuery query, CancellationToken cancellationToken = default);

    Task<DiemTongKetResponse> ChiTietAsync(string maDiem, CancellationToken cancellationToken = default);

    /// <summary>Giảng viên phụ trách chốt điểm cho một phiên (tạo mới hoặc cập nhật khi chưa khóa).</summary>
    Task<DiemTongKetResponse> ChotAsync(ChotDiemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Giảng viên ghi đè điểm tổng kết (bắt buộc lý do) — audit GHI_DE.</summary>
    Task<DiemTongKetResponse> DieuChinhAsync(string maDiem, DieuChinhDiemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Giáo vụ/Admin khóa điểm (công bố) — audit KHOA_DIEM.</summary>
    Task<DiemTongKetResponse> KhoaAsync(string maDiem, KhoaDiemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Giáo vụ/Admin mở khóa điểm — audit MO_HAN.</summary>
    Task<DiemTongKetResponse> MoKhoaAsync(string maDiem, KhoaDiemRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sinh viên xem điểm của mình — chỉ khi đã khóa.</summary>
    Task<DiemTongKetResponse> CuaToiAsync(string? maDot, CancellationToken cancellationToken = default);

    Task<DashboardDiemResponse> DashboardAsync(string maDot, CancellationToken cancellationToken = default);

    Task<XuatDiemResult> XuatCsvAsync(string maDot, CancellationToken cancellationToken = default);

    /// <summary>GV thành viên hội đồng nhập điểm blind 0–10 cho một bản ghi điểm (Đợt 3B).</summary>
    Task<DiemHoiDongTrangThaiResponse> NhapDiemHoiDongAsync(
        string maDiem,
        NhapDiemHoiDongRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Xem trạng thái nhập điểm hội đồng (blind nếu là GV thành viên thường).</summary>
    Task<DiemHoiDongTrangThaiResponse> XemDiemHoiDongAsync(
        string maDiem,
        CancellationToken cancellationToken = default);

    /// <summary>Thống kê điểm của đợt (chỉ đếm bản ghi đã KHÓA cho phân bố/trung bình).</summary>
    Task<ThongKeDiemResponse> ThongKeAsync(string maDot, CancellationToken cancellationToken = default);

    /// <summary>Xuất bảng điểm tổng hợp của đợt ra Excel (.xlsx) theo các thành phần điểm động.</summary>
    Task<XuatDiemResult> XuatExcelAsync(string maDot, CancellationToken cancellationToken = default);

    /// <summary>Nhập điểm thành phần tùy chỉnh theo loại người chấm (Đợt 3A, chuẩn bị cho hội đồng 3B).</summary>
    Task<DiemTongKetResponse> NhapThanhPhanAsync(
        string maDiem,
        string maThanhPhan,
        NhapThanhPhanRequest request,
        CancellationToken cancellationToken = default);
}
