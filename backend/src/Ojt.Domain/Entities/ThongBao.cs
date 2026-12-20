namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng thong_bao — thông báo trong ứng dụng gửi cho từng người dùng (P5.1).
/// Lưu ý: bảng này chỉ có da_xoa + ngay_tao (không có ngay_sua) nên không kế thừa BaseEntity.
/// </summary>
public class ThongBao : IDeleteAuditable
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>Người nhận thông báo (FK nguoi_dung).</summary>
    public string MaNguoiDung { get; set; } = string.Empty;

    /// <summary>Người gửi thông báo (FK nguoi_dung); null = hệ thống tự động.</summary>
    public string? MaNguoiGui { get; set; }

    /// <summary>Loại sự kiện nghiệp vụ (xem <see cref="Constants.LoaiSuKienThongBao"/>).</summary>
    public string LoaiSuKien { get; set; } = string.Empty;

    public string TieuDe { get; set; } = string.Empty;

    public string NoiDung { get; set; } = string.Empty;

    /// <summary>Đường dẫn trong ứng dụng để mở nhanh bản ghi liên quan.</summary>
    public string? UrlDiDen { get; set; }

    public bool DaDoc { get; set; }

    /// <summary>Đã gửi email thành công hay chưa (MailHog/SMTP).</summary>
    public bool DaGuiMail { get; set; }

    /// <summary>Thời điểm người nhận mở email (pixel theo dõi) lần đầu.</summary>
    public DateTime? NgayMoMail { get; set; }

    /// <summary>Thời điểm người nhận bấm link trong email lần đầu.</summary>
    public DateTime? NgayClickMail { get; set; }

    public DateTime? NgayDoc { get; set; }

    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public bool DaXoa { get; set; }

    public NguoiDung? NguoiDung { get; set; }

    public NguoiDung? NguoiGui { get; set; }
}
