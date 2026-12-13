namespace Ojt.Domain.Entities;

/// <summary>Bảng hoi_dong — hội đồng chấm điểm thực tập của một đợt (Đợt 3B).</summary>
public class HoiDong : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;
    public string TenHoiDong { get; set; } = string.Empty;
    public string? Phong { get; set; }
    public string? GhiChu { get; set; }

    public DotOjt? DotOjt { get; set; }
    public List<HoiDongThanhVien> ThanhViens { get; set; } = new();
    public List<HoiDongSinhVien> SinhViens { get; set; } = new();
}

/// <summary>Bảng hoi_dong_thanh_vien — giảng viên thành viên hội đồng. UNIQUE toàn phần (ma_hoi_dong, ma_giang_vien).</summary>
public class HoiDongThanhVien : BaseEntity, IDeleteAuditable
{
    public string MaHoiDong { get; set; } = string.Empty;
    public string MaGiangVien { get; set; } = string.Empty;

    public HoiDong? HoiDong { get; set; }
    public GiangVien? GiangVien { get; set; }
}

/// <summary>
/// Bảng hoi_dong_sinh_vien — sinh viên thuộc hội đồng trong đợt.
/// UNIQUE toàn phần (ma_sinh_vien, ma_dot): mỗi SV tối đa 1 hội đồng/đợt.
/// </summary>
public class HoiDongSinhVien : BaseEntity, IDeleteAuditable
{
    public string MaHoiDong { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;

    public HoiDong? HoiDong { get; set; }
    public SinhVien? SinhVien { get; set; }
    public DotOjt? DotOjt { get; set; }
}

/// <summary>
/// Bảng diem_hoi_dong — điểm từng GV thành viên nhập riêng cho một bản ghi điểm tổng kết (thang 0–10, blind).
/// UNIQUE toàn phần (ma_diem_tong_ket, ma_giang_vien).
/// </summary>
public class DiemHoiDong : BaseEntity, IDeleteAuditable
{
    public string MaDiemTongKet { get; set; } = string.Empty;
    public string MaGiangVien { get; set; } = string.Empty;

    /// <summary>Điểm GV nhập thang 0–10 (CHECK 0–10); trung bình hội đồng quy về 100 ở tầng diem_thanh_phan.</summary>
    public decimal Diem { get; set; }

    public string? GhiChu { get; set; }

    public DiemTongKet? DiemTongKet { get; set; }
    public GiangVien? GiangVien { get; set; }
}

/// <summary>Bảng feedback_dn — đánh giá của SV đã hoàn thành phiên chính về doanh nghiệp. UNIQUE toàn phần theo phiên.</summary>
public class FeedbackDn : BaseEntity, IDeleteAuditable
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;

    /// <summary>Mức hài lòng 1–5 (CHECK).</summary>
    public int DiemHaiLong { get; set; }

    public string? NhanXet { get; set; }

    public PhienOjt? PhienOjt { get; set; }
    public SinhVien? SinhVien { get; set; }
    public DoanhNghiep? DoanhNghiep { get; set; }
}
