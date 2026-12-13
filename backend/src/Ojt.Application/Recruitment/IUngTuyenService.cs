using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Nghiệp vụ hồ sơ ứng tuyển (P2.4 – P2.6).</summary>
public interface IUngTuyenService
{
    Task<PagedResult<HoSoUngTuyenResponse>> DanhSachAsync(HoSoUngTuyenQuery query, CancellationToken cancellationToken = default);

    Task<HoSoUngTuyenResponse> ChiTietAsync(string maHoSo, CancellationToken cancellationToken = default);

    /// <summary>Sinh viên nộp hồ sơ – mỗi SV chỉ 1 hồ sơ / bài tuyển dụng.</summary>
    Task<HoSoUngTuyenResponse> NopHoSoAsync(NopHoSoRequest request, CancellationToken cancellationToken = default);

    /// <summary>Giảng viên/giáo vụ thêm hồ sơ sinh viên vào bài tuyển dụng (bỏ qua hạn nộp, chỉ tiêu).</summary>
    Task<HoSoUngTuyenResponse> ThemSinhVienAsync(ThemSinhVienVaoBaiRequest request, CancellationToken cancellationToken = default);

    /// <summary>Doanh nghiệp mời phỏng vấn online.</summary>
    Task<HoSoUngTuyenResponse> MoiPhongVanAsync(string maHoSo, MoiPhongVanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Doanh nghiệp nhập kết quả; tiếp nhận sẽ trừ slot trong transaction (P2.5).</summary>
    Task<KetQuaTiepNhanResponse> KetQuaPhongVanAsync(string maHoSo, KetQuaPhongVanRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sinh viên hủy hồ sơ chưa có kết quả (hồ sơ random chốt danh sách bị chặn 409).</summary>
    Task HuyAsync(string maHoSo, CancellationToken cancellationToken = default);

    /// <summary>HR gán mentor phụ trách hồ sơ ứng tuyển.</summary>
    Task<HoSoUngTuyenResponse> GanMentorAsync(string maHoSo, GanMentorRequest request, CancellationToken cancellationToken = default);

    /// <summary>Danh sách mentor của doanh nghiệp (dùng cho hộp chọn gán mentor).</summary>
    Task<List<NhanVienDnResponse>> DanhSachMentorAsync(string? maDoanhNghiep, CancellationToken cancellationToken = default);
}
