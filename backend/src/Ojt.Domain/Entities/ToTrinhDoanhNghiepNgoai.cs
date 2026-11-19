namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng to_trinh_doanh_nghiep_ngoai — sinh viên đề xuất doanh nghiệp ngoài liên kết,
/// nhà trường kiểm tra và duyệt; duyệt xong có thể gắn/tạo doanh_nghiep (P3.6).
/// </summary>
public class ToTrinhDoanhNghiepNgoai : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;

    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? MaSoThue { get; set; }
    public string? DiaChi { get; set; }
    public string? LinhVuc { get; set; }
    public string? ViTriThucTap { get; set; }

    public string? NguoiHuongDan { get; set; }
    public string? ChucVuNguoiHuongDan { get; set; }
    public string? EmailNguoiHuongDan { get; set; }
    public string? SoDienThoaiNguoiHuongDan { get; set; }

    public string? LyDoChon { get; set; }

    public string TrangThaiDuyet { get; set; } = Constants.TrangThaiDuyetToTrinh.ChoDuyet;

    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? GhiChuKiemTra { get; set; }

    /// <summary>Doanh nghiệp được gắn sau khi duyệt (FK doanh_nghiep).</summary>
    public string? MaDoanhNghiep { get; set; }

    public SinhVien? SinhVien { get; set; }
    public DotOjt? DotOjt { get; set; }
    public DoanhNghiep? DoanhNghiep { get; set; }
}
