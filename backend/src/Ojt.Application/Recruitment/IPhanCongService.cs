using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Application.Recruitment;

/// <summary>Phân công đợt (Đợt 2B): nhóm SV có việc, random chốt danh sách, xin thêm slot, random GVHD.</summary>
public interface IPhanCongService
{
    Task<PhanCongSinhVienResponse> SinhVienCuaDotAsync(string maDot, CancellationToken cancellationToken = default);

    Task<TinRandomResponse> TinRandomAsync(string maDot, CancellationToken cancellationToken = default);

    Task<RandomPreviewResponse> RandomPreviewAsync(
        string maDot,
        RandomPreviewRequest request,
        CancellationToken cancellationToken = default);

    Task<RandomConfirmResponse> RandomConfirmAsync(
        string maDot,
        RandomConfirmRequest request,
        CancellationToken cancellationToken = default);

    Task<YeuCauThemSlotResponse> GuiYeuCauThemSlotAsync(
        string maBai,
        TaoYeuCauThemSlotRequest request,
        CancellationToken cancellationToken = default);

    Task<YeuCauThemSlotResponse> PhanHoiYeuCauAsync(
        string maBai,
        string maYeuCau,
        PhanHoiYeuCauRequest request,
        CancellationToken cancellationToken = default);

    Task<List<YeuCauThemSlotResponse>> DanhSachYeuCauAsync(
        string maDot,
        CancellationToken cancellationToken = default);

    Task<GvhdPreviewResponse> RandomGvhdPreviewAsync(string maDot, CancellationToken cancellationToken = default);

    Task<GvhdConfirmResponse> RandomGvhdConfirmAsync(
        string maDot,
        GvhdConfirmRequest request,
        CancellationToken cancellationToken = default);
}
