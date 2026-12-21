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

    /// <summary>Gửi một mục hàng đợi mail (dùng cho job nền); cập nhật trạng thái khi thành công.</summary>
    Task<bool> GuiLaiMailHangDoiAsync(object hangDoiMail, CancellationToken cancellationToken = default);

    /// <summary>Xếp một mail vào hàng đợi gửi bền vững (job nền sẽ gửi lại khi SMTP hồi phục).</summary>
    Task XepHangMailAsync(string? maThongBao, string denEmail, string tieuDe, string noiDung, string? urlDiDen, string? tenNguoiNhan, CancellationToken cancellationToken = default);

    /// <summary>Gửi lại email cho một thông báo cụ thể (đã có trong DB); false nếu không gửi được.</summary>
    Task<bool> GuiLaiMailAsync(string maThongBao, CancellationToken cancellationToken = default);

    /// <summary>Dọn thông báo đã xóa mềm quá 30 ngày; trả số bản ghi đã xóa cứng.</summary>
    Task<int> LapThoiHanLuuTruAsync(CancellationToken cancellationToken = default);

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
