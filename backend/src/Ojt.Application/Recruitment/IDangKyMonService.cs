using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>
/// Đăng ký học phần theo đợt: giáo vụ import danh sách sinh viên đăng ký
/// Học kỳ doanh nghiệp / Thực tập tốt nghiệp; sinh viên xem đăng ký của mình.
/// </summary>
public interface IDangKyMonService
{
    Task<List<HocPhanResponse>> DanhSachHocPhanAsync(string? loaiMon, CancellationToken cancellationToken = default);

    Task<PagedResult<DangKyMonResponse>> DanhSachAsync(string maDot, DangKyMonQuery query, CancellationToken cancellationToken = default);

    Task<ImportDangKyMonResponse> ImportAsync(string maDot, ImportDangKyMonRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maDot, string maDangKy, CancellationToken cancellationToken = default);

    Task<List<DangKyCuaToiResponse>> CuaToiAsync(CancellationToken cancellationToken = default);

    /// <summary>Import danh mục lớp học phần từ QLDT: cập nhật ngày hiệu lực/tên/tín chỉ theo mã QLDT.</summary>
    Task<ImportQldtResponse> ImportQldtAsync(ImportQldtRequest request, CancellationToken cancellationToken = default);
}
