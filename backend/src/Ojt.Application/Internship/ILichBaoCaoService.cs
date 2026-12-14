using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Lịch nộp báo cáo theo đợt: giáo vụ cấu hình, khóa/mở hạn nộp (P3.4).</summary>
public interface ILichBaoCaoService
{
    Task<PagedResult<LichBaoCaoResponse>> DanhSachAsync(LichBaoCaoQuery query, CancellationToken cancellationToken = default);
    Task<LichBaoCaoResponse> ChiTietAsync(string maLich, CancellationToken cancellationToken = default);
    Task<LichBaoCaoResponse> TaoAsync(TaoLichBaoCaoRequest request, CancellationToken cancellationToken = default);
    Task<LichBaoCaoResponse> SuaAsync(string maLich, SuaLichBaoCaoRequest request, CancellationToken cancellationToken = default);
    Task<LichBaoCaoResponse> DoiKhoaAsync(string maLich, DoiKhoaLichBaoCaoRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maLich, CancellationToken cancellationToken = default);

    /// <summary>GVHD tạo lịch riêng cho nhóm của mình (ma_giang_vien lấy từ hồ sơ GV đăng nhập).</summary>
    Task<LichBaoCaoResponse> TaoCaNhanAsync(TaoLichCaNhanRequest request, CancellationToken cancellationToken = default);

    /// <summary>GVHD sửa lịch RIÊNG của mình (không sửa được mốc chung/lịch người khác).</summary>
    Task<LichBaoCaoResponse> SuaCaNhanAsync(
        string maLich,
        SuaLichBaoCaoRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>GVHD xoá mềm lịch RIÊNG của mình.</summary>
    Task XoaCaNhanAsync(string maLich, CancellationToken cancellationToken = default);
}
