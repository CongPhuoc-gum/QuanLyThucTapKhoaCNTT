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
}
