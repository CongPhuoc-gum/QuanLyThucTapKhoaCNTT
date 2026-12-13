namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng diem_tong_ket — điểm tổng kết của một sinh viên trong một đợt (P4.4).
/// <c>DiemTong</c> do service tính từ trọng số động (Đợt 3A, không còn GENERATED),
/// <c>DiemTongDieuChinh</c> do giảng viên quyết định và phải kèm lý do (<c>LyDoSuaDiem</c>).
/// </summary>
public class DiemTongKet : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;

    /// <summary>Điểm doanh nghiệp chấm (0–100), null khi chưa chấm.</summary>
    public decimal? DiemThucTap { get; set; }

    /// <summary>Điểm giảng viên chấm sản phẩm (0–100), null khi chưa chấm.</summary>
    public decimal? DiemSanPham { get; set; }

    public short TrongSoDoanhNghiep { get; set; } = 30;
    public short TrongSoGiangVien { get; set; } = 70;

    /// <summary>
    /// Điểm tổng tự động do service tính lại mỗi lần ghi điểm (trọng số động Đợt 3A);
    /// NULL khi còn thành phần có trọng số > 0 chưa có điểm.
    /// </summary>
    public decimal? DiemTong { get; set; }

    /// <summary>Điểm giảng viên quyết định/ghi đè; null = dùng điểm tổng tự động.</summary>
    public decimal? DiemTongDieuChinh { get; set; }

    /// <summary>A / B / C / D / F / W (rút – ngừng) / I (chưa đủ điểm).</summary>
    public string? XepLoai { get; set; }

    /// <summary>ChuaKhoa / DaKhoa.</summary>
    public string TrangThaiKhoa { get; set; } = Constants.TrangThaiKhoaDiem.ChuaKhoa;

    public string? NguoiKhoa { get; set; }
    public DateTime? NgayKhoa { get; set; }

    /// <summary>Lý do khi giảng viên ghi đè điểm tổng kết (bắt buộc khi có điều chỉnh).</summary>
    public string? LyDoSuaDiem { get; set; }

    public DotOjt? DotOjt { get; set; }
    public SinhVien? SinhVien { get; set; }
    public NguoiDung? NguoiKhoaNavigation { get; set; }
}
