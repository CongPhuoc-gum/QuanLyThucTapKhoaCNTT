namespace Ojt.Domain.Entities;

/// <summary>
/// Hàng đợi gửi email: thông báo gửi trượt (SMTP lỗi) được xếp hàng và job nền
/// NhacHanNopHostedService gửi lại theo nhịp cho tới khi thành công hoặc đạt số lần thử tối đa.
/// </summary>
public class HangDoiMail : BaseEntity, IDeleteAuditable
{
    /// <summary>Thông báo nguồn (FK thong_bao); null = mail nghiệp vụ đứng riêng (không gắn thông báo).</summary>
    public string? MaThongBao { get; set; }

    public string DenEmail { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;

    /// <summary>Nội dung text thuần (bản HTML dựng lại lúc gửi từ TieuDe/NoiDung/UrlTrienKhai).</summary>
    public string NoiDung { get; set; } = string.Empty;

    /// <summary>Đường dẫn đích trong hệ thống để gắn vào nút mail (có thể null với mail nghiệp vụ riêng).</summary>
    public string? UrlDiDen { get; set; }

    /// <summary>Người nhận hiển thị để chào trong HTML (tùy chọn).</summary>
    public string? TenNguoiNhan { get; set; }

    /// <summary>ChoDuyet/GuiThanhCong/DaThatBai/YcHuy.</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiHangDoiMail.ChoDuyet;

    public int SoLanThu { get; set; }

    /// <summary>Lần thử tiếp theo (UTC); null qua xử lý ngay lần chạy job sau.</summary>
    public DateTime? LanThuTiepTheo { get; set; }

    public DateTime? NgayGuiThanhCong { get; set; }
    public string? LoiCuoi { get; set; }
}
