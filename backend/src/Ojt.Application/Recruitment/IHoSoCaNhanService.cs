using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Hồ sơ cá nhân (CV) của sinh viên — chọn khi ứng tuyển (P2.4 bổ sung).</summary>
public interface IHoSoCaNhanService
{
    Task<List<HoSoCaNhanResponse>> DanhSachAsync(HoSoCaNhanQuery query, CancellationToken cancellationToken = default);

    Task<HoSoCaNhanResponse> ChiTietAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default);

    Task<HoSoCaNhanResponse> TaoAsync(LuuHoSoCaNhanRequest request, CancellationToken cancellationToken = default);

    Task<HoSoCaNhanResponse> SuaAsync(string maHoSoCaNhan, LuuHoSoCaNhanRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default);

    /// <summary>Sinh viên tải file PDF cho hồ sơ của mình (tối đa 5 MB).</summary>
    Task<HoSoCaNhanResponse> TaiFileCvAsync(
        string maHoSoCaNhan,
        string tenFile,
        string? loaiFile,
        byte[] duLieu,
        CancellationToken cancellationToken = default);

    /// <summary>Tải nội dung file CV (chủ hồ sơ, GV/GV, DN có quyền xem).</summary>
    Task<FileCvResult> LayFileCvAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default);

    /// <summary>Sinh viên xóa file PDF khỏi hồ sơ của mình.</summary>
    Task XoaFileCvAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default);

    /// <summary>Giảng viên/giáo vụ tìm sinh viên để thêm vào bài tuyển dụng.</summary>
    Task<List<SinhVienChonResponse>> TimSinhVienAsync(string? tuKhoa, CancellationToken cancellationToken = default);
}
