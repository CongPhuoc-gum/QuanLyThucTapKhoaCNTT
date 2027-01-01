using Ojt.Application.Companies.Dtos;

namespace Ojt.Application.Companies;

/// <summary>Gửi thư cho doanh nghiệp (2 kênh: HeThong qua SMTP, MailCaNhan qua mailto: của người gửi).</summary>
public interface IThuDoanhNghiepService
{
    Task<MauThuTheoDoanhNghiepResponse> LayMauAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default);

    Task<GuiThuDoanhNghiepResponse> GuiAsync(
        GuiThuDoanhNghiepRequest request,
        CancellationToken cancellationToken = default);

    Task<GuiHangLoatThuDoanhNghiepResponse> GuiHangLoatAsync(
        GuiHangLoatThuDoanhNghiepRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Lịch sử thư của một DN — tối đa 50 bản ghi mới nhất.</summary>
    Task<List<LichSuThuDnResponse>> LichSuAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default);
}
