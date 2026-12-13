namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng dot_thanh_phan_diem — cấu hình trọng số động của một đợt (Đợt 2A chỉ lưu cấu hình;
/// công thức tính điểm đổi ở Đợt 3, cột GENERATED diem_tong chưa đụng).
/// </summary>
public class DotThanhPhanDiem : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;
    public string TenThanhPhan { get; set; } = string.Empty;

    /// <summary>DoanhNghiep / GiangVienHD / HoiDong / TruongBoMon (CHECK constraint).</summary>
    public string LoaiNguoiCham { get; set; } = Constants.LoaiNguoiChamDiem.GiangVienHD;

    /// <summary>Trọng số % (&gt; 0); tổng các thành phần trong đợt phải bằng 100.</summary>
    public int TrongSo { get; set; }

    public int ThuTu { get; set; }

    public DotOjt? DotOjt { get; set; }
}
