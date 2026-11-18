using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Tờ trình doanh nghiệp ngoài liên kết: SV khai, giáo vụ duyệt (P3.6).</summary>
public interface IToTrinhDnNgoaiService
{
    Task<PagedResult<ToTrinhDnNgoaiResponse>> DanhSachAsync(ToTrinhDnNgoaiQuery query, CancellationToken cancellationToken = default);
    Task<ToTrinhDnNgoaiResponse> ChiTietAsync(string maToTrinh, CancellationToken cancellationToken = default);
    Task<ToTrinhDnNgoaiResponse> TaoAsync(TaoToTrinhDnNgoaiRequest request, CancellationToken cancellationToken = default);
    Task<ToTrinhDnNgoaiResponse> SuaAsync(string maToTrinh, SuaToTrinhDnNgoaiRequest request, CancellationToken cancellationToken = default);
    Task<ToTrinhDnNgoaiResponse> DuyetAsync(string maToTrinh, DuyetToTrinhRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maToTrinh, CancellationToken cancellationToken = default);
}
