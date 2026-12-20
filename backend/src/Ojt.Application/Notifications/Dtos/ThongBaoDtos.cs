namespace Ojt.Application.Notifications.Dtos;

/// <summary>Bộ lọc thông báo của chính người dùng đang đăng nhập.</summary>
public class ThongBaoQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    /// <summary>TRUE = đã đọc, FALSE = chưa đọc, null = tất cả.</summary>
    public bool? DaDoc { get; set; }

    public string? LoaiSuKien { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
}

public class ThongBaoResponse
{
    public string MaThongBao { get; set; } = string.Empty;
    public string MaNguoiDung { get; set; } = string.Empty;
    public string LoaiSuKien { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? UrlDiDen { get; set; }
    public string? MaNguoiGui { get; set; }
    public string? HoTenNguoiGui { get; set; }
    public bool DaDoc { get; set; }
    public bool DaGuiMail { get; set; }
    public DateTime? NgayMoMail { get; set; }
    public DateTime? NgayClickMail { get; set; }
    public DateTime? NgayDoc { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>
/// Giáo vụ/Admin gửi thông báo thủ công cho một người dùng hoặc toàn bộ một vai trò.
/// Trưởng bộ môn/Giảng viên gửi theo đợt: truyền MaDot + NhomTrienKhai.
/// Phải truyền đúng một trong các cách: MaNguoiDung, VaiTro, hoặc (MaDot + NhomTrienKhai).
/// </summary>
public class GuiThongBaoRequest
{
    public string? MaNguoiDung { get; set; }

    /// <summary>Đợt triển khai (khi NhomTrienKhai có giá trị).</summary>
    public string? MaDot { get; set; }

    /// <summary>
    /// Nhóm triển khai trong đợt: SinhVienCuaToi | GiangVienCuaDot | MentorCuaDot |
    /// SinhVienCuaDot | NhanVienDnCuaDot. Bỏ trống = gửi theo MaNguoiDung/VaiTro như cũ.
    /// </summary>
    public string? NhomTrienKhai { get; set; }

    /// <summary>Một trong 8 vai trò (xem VaiTro).</summary>
    public string? VaiTro { get; set; }

    public string TieuDe { get; set; } = string.Empty;

    public string NoiDung { get; set; } = string.Empty;

    public string? UrlDiDen { get; set; }

    /// <summary>Gửi kèm email cho người nhận (mặc định có).</summary>
    public bool GuiMail { get; set; } = true;
}

public class GuiThongBaoResponse
{
    public int SoNguoiNhan { get; set; }
    public IReadOnlyList<ThongBaoResponse> ThongBaos { get; set; } = Array.Empty<ThongBaoResponse>();
}

public class SoChuaDocResponse
{
    public int SoChuaDoc { get; set; }
}

/// <summary>Kết quả chạy job nhắc hạn (lịch nộp, hạn nộp điểm, nhật ký quá hạn, digest việc buổi sáng).</summary>
public class NhacHanNopResponse
{
    public int SoLichSapHetHan { get; set; }
    public int SoThongBaoDaGui { get; set; }
    public int SoThongBaoBoQua { get; set; }

    /// <summary>Số đợt sắp đến hạn nộp điểm trong cửa sổ nhắc.</summary>
    public int SoDotSapHetHanNopDiem { get; set; }

    /// <summary>Số thông báo nhắc hạn nộp điểm đã gửi (GVHD + mentor của đợt).</summary>
    public int SoThongBaoHanDiemDaGui { get; set; }

    /// <summary>Số mentor nhận nhắc nhật ký chờ duyệt quá 3 ngày.</summary>
    public int SoMentorDuocNhacNhatKy { get; set; }

    /// <summary>Số digest “việc cần xử lý hôm nay” đã gửi (tối đa 1/người/ngày).</summary>
    public int SoDigestDaGui { get; set; }
}
