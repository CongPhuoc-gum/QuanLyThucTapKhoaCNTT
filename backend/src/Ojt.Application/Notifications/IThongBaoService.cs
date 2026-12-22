using Ojt.Application.Common;
using Ojt.Application.Notifications.Dtos;

namespace Ojt.Application.Notifications;

/// <summary>
/// Quản lý thông báo trong ứng dụng của người dùng (P5.1):
/// danh sách, đếm chưa đọc, đánh dấu đã đọc, gửi thủ công và xoá mềm.
/// </summary>
public interface IThongBaoService
{
    Task<PagedResult<ThongBaoResponse>> DanhSachAsync(ThongBaoQuery query, CancellationToken cancellationToken = default);

    Task<ThongBaoResponse> ChiTietAsync(string maThongBao, CancellationToken cancellationToken = default);

    Task<SoChuaDocResponse> DemChuaDocAsync(CancellationToken cancellationToken = default);

    Task<ThongBaoResponse> DanhDauDaDocAsync(string maThongBao, CancellationToken cancellationToken = default);

    Task<int> DanhDauTatCaDaDocAsync(CancellationToken cancellationToken = default);

    Task<GuiThongBaoResponse> GuiAsync(GuiThongBaoRequest request, CancellationToken cancellationToken = default);

    Task XoaAsync(string maThongBao, CancellationToken cancellationToken = default);

    /// <summary>Danh mục mẫu mail nghiệp vụ (dùng cho form gửi thông báo chọn mẫu).</summary>
    Task<IReadOnlyList<Dtos.MauMailResponse>> DanhSachMauMailAsync(CancellationToken cancellationToken = default);

    /// <summary>Gửi mail HTML theo mẫu nghiệp vụ từ trang Gửi mail riêng (Giáo vụ/Admin).</summary>
    Task<GuiThongBaoResponse> GuiMailTheoMauAsync(GuiMailTheoMauRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gửi lại email cho thông báo của chính người dùng đang đăng nhập.</summary>
    Task GuiLaiMailCuaToiAsync(string maThongBao, CancellationToken cancellationToken = default);

    /// <summary>Ghi nhận mở email từ pixel theo dõi (token đã ký ở tầng controller); trả URL đích nếu có.</summary>
    Task<string?> GhiNhanMoMailAsync(string maThongBao, CancellationToken cancellationToken = default);

    /// <summary>Ghi nhận click link trong email (token đã ký ở tầng controller); trả URL đích tuyệt đối.</summary>
    Task<string?> GhiNhanClickMailAsync(string maThongBao, string? publicBaseUrl, CancellationToken cancellationToken = default);
}
