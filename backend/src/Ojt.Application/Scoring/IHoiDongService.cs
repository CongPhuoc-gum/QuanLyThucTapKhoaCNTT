using Ojt.Application.Scoring.Dtos;

namespace Ojt.Application.Scoring;

/// <summary>Hội đồng chấm điểm (Đợt 3B): tạo/sửa/xóa hội đồng, gán-gỡ sinh viên, nhập điểm blind 0–10.</summary>
public interface IHoiDongService
{
    Task<List<HoiDongResponse>> DanhSachAsync(string? maDot, CancellationToken cancellationToken = default);

    /// <summary>Danh sách giảng viên đang hoạt động cho ô chọn thành viên (chỉ Trưởng bộ môn/Admin).</summary>
    Task<List<GiangVienChonResponse>> DanhSachGiangVienChonAsync(CancellationToken cancellationToken = default);

    Task<HoiDongResponse> TaoAsync(TaoHoiDongRequest request, CancellationToken cancellationToken = default);

    /// <summary>Tạo hàng loạt nhiều hội đồng kèm sinh viên trong 1 transaction (wizard Chia hội đồng).</summary>
    Task<List<HoiDongResponse>> ThemHangLoatAsync(TaoHangLoatHoiDongRequest request, CancellationToken cancellationToken = default);

    Task<HoiDongResponse> SuaAsync(string maHoiDong, SuaHoiDongRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maHoiDong, CancellationToken cancellationToken = default);

    Task<HoiDongResponse> GanSinhVienAsync(
        string maHoiDong,
        GanSinhVienHoiDongRequest request,
        CancellationToken cancellationToken = default);

    Task GoSinhVienAsync(
        string maHoiDong,
        string maSinhVien,
        CancellationToken cancellationToken = default);
}
