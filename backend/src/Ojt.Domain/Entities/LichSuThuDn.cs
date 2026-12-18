namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng lich_su_thu_dn — lịch sử thư lãnh đạo gửi cho doanh nghiệp (2 kênh: HeThong qua SMTP hệ thống,
/// MailCaNhan chỉ ghi nhận đã mở trình soạn mail cá nhân — xem ghi chú ở TrangThaiGuiThu).
/// </summary>
public class LichSuThuDn : BaseEntity, IDeleteAuditable
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string MaNguoiGui { get; set; } = string.Empty;

    /// <summary>Snapshot họ tên người gửi lúc gửi (không đổi khi tài khoản đổi tên sau này).</summary>
    public string TenNguoiGui { get; set; } = string.Empty;

    /// <summary>Snapshot chức vụ người gửi lúc gửi (chuỗi dễ đọc, nullable).</summary>
    public string? ChucVuNguoiGui { get; set; }

    public string EmailDich { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;

    /// <summary>HeThong / MailCaNhan (CHECK constraint).</summary>
    public string Kenh { get; set; } = string.Empty;

    /// <summary>CamOnHopTac / CamOnTiepNhanSV / ThongBaoChung / TuyChinh (CHECK constraint).</summary>
    public string MauThu { get; set; } = string.Empty;

    /// <summary>DaGui / DaMoSoanMail / ChuaGuiDuocMail (CHECK constraint).</summary>
    public string TrangThai { get; set; } = string.Empty;

    public DateTime NgayGui { get; set; }

    public DoanhNghiep? DoanhNghiep { get; set; }
    public NguoiDung? NguoiGui { get; set; }
}
