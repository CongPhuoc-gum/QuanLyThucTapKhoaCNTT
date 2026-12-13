using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Phiên thực tập: tạo sau khi SV được tiếp nhận, gán GVHD, đổi trạng thái (P3.1).</summary>
public interface IPhienOjtService
{
    Task<PagedResult<PhienOjtResponse>> DanhSachAsync(PhienOjtQuery query, CancellationToken cancellationToken = default);
    Task<PhienOjtResponse> ChiTietAsync(string maPhien, CancellationToken cancellationToken = default);
    Task<PhienOjtResponse> TaoAsync(TaoPhienOjtRequest request, CancellationToken cancellationToken = default);
    Task<ImportPhienOjtResponse> ImportAsync(ImportPhienOjtRequest request, CancellationToken cancellationToken = default);
    Task<PhienOjtResponse> SuaAsync(string maPhien, SuaPhienOjtRequest request, CancellationToken cancellationToken = default);
    Task<PhienOjtResponse> DoiTrangThaiAsync(string maPhien, DoiTrangThaiPhienRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maPhien, CancellationToken cancellationToken = default);

    /// <summary>Đưa phiên phụ lên làm phiên chính của SV trong đợt (chỉ khi phiên chính cũ đã Rut/Ngung hoặc không còn).</summary>
    Task<PhienOjtResponse> DatPhienChinhAsync(string maPhien, CancellationToken cancellationToken = default);
}
