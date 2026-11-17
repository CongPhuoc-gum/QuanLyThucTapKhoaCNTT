using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Nghiệp vụ bài tuyển dụng (P2.2 – P2.3).</summary>
public interface IBaiTuyenDungService
{
    Task<PagedResult<BaiTuyenDungResponse>> DanhSachAsync(BaiTuyenDungQuery query, CancellationToken cancellationToken = default);

    Task<BaiTuyenDungResponse> ChiTietAsync(string maBai, CancellationToken cancellationToken = default);

    Task<BaiTuyenDungResponse> TaoAsync(TaoBaiTuyenDungRequest request, CancellationToken cancellationToken = default);

    Task<BaiTuyenDungResponse> SuaAsync(string maBai, SuaBaiTuyenDungRequest request, CancellationToken cancellationToken = default);

    /// <summary>Giáo vụ / Admin duyệt bài → hiện cho sinh viên.</summary>
    Task<BaiTuyenDungResponse> DuyetAsync(string maBai, CancellationToken cancellationToken = default);

    /// <summary>Giáo vụ / Admin trả bài về cho doanh nghiệp sửa.</summary>
    Task<BaiTuyenDungResponse> TraVeAsync(string maBai, TraVeBaiTuyenDungRequest request, CancellationToken cancellationToken = default);

    /// <summary>Doanh nghiệp đóng bài tuyển (hết nhu cầu).</summary>
    Task<BaiTuyenDungResponse> DongAsync(string maBai, CancellationToken cancellationToken = default);

    Task XoaAsync(string maBai, CancellationToken cancellationToken = default);

    Task<List<DanhMucKyNangResponse>> DanhSachKyNangAsync(CancellationToken cancellationToken = default);
}
