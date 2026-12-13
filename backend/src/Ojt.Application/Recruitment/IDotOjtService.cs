using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Nghiệp vụ đợt thực tập (P2.1).</summary>
public interface IDotOjtService
{
    Task<PagedResult<DotOjtResponse>> DanhSachAsync(DotOjtQuery query, CancellationToken cancellationToken = default);

    Task<DotOjtResponse> ChiTietAsync(string maDot, CancellationToken cancellationToken = default);

    Task<DotOjtResponse> TaoAsync(TaoDotOjtRequest request, CancellationToken cancellationToken = default);

    Task<DotOjtResponse> SuaAsync(string maDot, SuaDotOjtRequest request, CancellationToken cancellationToken = default);

    Task<DotOjtResponse> DoiTrangThaiAsync(string maDot, DoiTrangThaiDotRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maDot, CancellationToken cancellationToken = default);

    /// <summary>Danh sách thành phần điểm động của đợt (theo Thứ tự cấu hình).</summary>
    Task<List<ThanhPhanDiemResponse>> DanhSachThanhPhanDiemAsync(
        string maDot,
        CancellationToken cancellationToken = default);

    /// <summary>Thay toàn bộ cấu hình thành phần điểm (khóa sửa khi đã có điểm đầu tiên → 409).</summary>
    Task<List<ThanhPhanDiemResponse>> LuuThanhPhanDiemAsync(
        string maDot,
        LuuThanhPhanDiemRequest request,
        CancellationToken cancellationToken = default);
}
