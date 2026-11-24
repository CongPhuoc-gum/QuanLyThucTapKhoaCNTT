using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Bài nộp: SV nộp nhiều phiên bản, GV/mentor xem và chấm điểm (P3.5).</summary>
public interface IBaiNopService
{
    Task<PagedResult<BaiNopResponse>> DanhSachAsync(BaiNopQuery query, CancellationToken cancellationToken = default);
    Task<BaiNopResponse> ChiTietAsync(string maBaiNop, CancellationToken cancellationToken = default);
    Task<BaiNopResponse> NopAsync(TaoBaiNopRequest request, CancellationToken cancellationToken = default);
    Task<BaiNopResponse> ChamAsync(string maBaiNop, ChamBaiNopRequest request, CancellationToken cancellationToken = default);
    Task XoaAsync(string maBaiNop, CancellationToken cancellationToken = default);
}
