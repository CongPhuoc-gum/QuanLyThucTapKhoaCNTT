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

    /// <summary>SV chủ phiên tải file thật kèm bài nộp vừa tạo (tối đa 5 MB, kiểm tra đuôi + magic bytes).</summary>
    Task<BaiNopResponse> UploadFileAsync(string maBaiNop, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default);

    /// <summary>Lấy nội dung file bài nộp để tải xuống theo DataScope xem bài nộp.</summary>
    Task<FileBaiNopResult> LayFileAsync(string maBaiNop, CancellationToken cancellationToken = default);
}
