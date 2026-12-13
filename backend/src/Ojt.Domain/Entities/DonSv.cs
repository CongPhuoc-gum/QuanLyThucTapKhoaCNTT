namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng don_sv — đơn đổi chỗ thực tập / làm thêm doanh nghiệp thứ 2 của sinh viên (Đợt 2B:
/// đổi chỗ và làm thêm có tin đích; không làm random/phân công ở đây).
/// </summary>
public class DonSv : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;

    /// <summary>DoiCho / LamThemDNThu2 (CHECK constraint).</summary>
    public string LoaiDon { get; set; } = Constants.LoaiDonSv.DoiCho;

    /// <summary>Phiên chính hiện tại khi nộp đơn (FK phien_ojt, nullable — tự suy từ phiên chính).</summary>
    public string? MaPhienHienTai { get; set; }

    /// <summary>Tin đích ở doanh nghiệp mới (FK bai_tuyen_dung, nullable khi chỉ khai tên DN).</summary>
    public string? MaBaiDnMoi { get; set; }

    /// <summary>Tên DN đích dạng text khi chưa có tin (chỉ dùng cho LamThemDNThu2).</summary>
    public string? TenDnMoi { get; set; }

    public string LyDo { get; set; } = string.Empty;

    /// <summary>ChoDuyet / DaDuyet / DaTuChoi (CHECK constraint).</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiDonSv.ChoDuyet;

    public string? MaNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }

    public SinhVien? SinhVien { get; set; }
    public DotOjt? DotOjt { get; set; }
    public PhienOjt? PhienHienTai { get; set; }
    public BaiTuyenDung? BaiDnMoi { get; set; }
    public NguoiDung? NguoiDuyet { get; set; }
}
