using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship;

/// <summary>Feedback doanh nghiệp của sinh viên đã hoàn thành phiên chính (Đợt 3B).</summary>
public interface IFeedbackDnService
{
    Task<FeedbackDnResponse> TaoAsync(TaoFeedbackDnRequest request, CancellationToken cancellationToken = default);

    Task<List<FeedbackDnResponse>> CuaToiAsync(CancellationToken cancellationToken = default);

    Task<UyTinDoanhNghiepResponse> UyTinCuaDoanhNghiepAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default);
}
