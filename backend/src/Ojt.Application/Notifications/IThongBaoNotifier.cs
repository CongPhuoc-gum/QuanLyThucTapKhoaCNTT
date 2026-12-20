using Ojt.Application.Notifications.Dtos;

namespace Ojt.Application.Notifications;

/// <summary>
/// Phát thông báo từ nghiệp vụ (mời/kết quả phỏng vấn, duyệt bài, duyệt nhật ký,
/// công bố điểm, nhắc hạn nộp...). Lỗi gửi thông báo KHÔNG được làm hỏng nghiệp vụ chính.
/// </summary>
public interface IThongBaoNotifier
{
    Task<ThongBaoResponse?> GuiAsync(
        string maNguoiDung,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null);

    Task<int> GuiNhieuAsync(
        IEnumerable<string> maNguoiDungs,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null);

    /// <summary>Kiểm tra đã từng gửi cùng loại sự kiện + URL cho người dùng (chống nhắc trùng).</summary>
    Task<bool> DaGuiTruocDoAsync(
        string maNguoiDung,
        string loaiSuKien,
        string? urlDiDen,
        CancellationToken cancellationToken = default);
}

/// <summary>Job nhắc hạn nộp báo cáo trước 3 ngày (P5.1).</summary>
public interface INhacHanNopService
{
    Task<NhacHanNopResponse> ChayAsync(CancellationToken cancellationToken = default);
}
