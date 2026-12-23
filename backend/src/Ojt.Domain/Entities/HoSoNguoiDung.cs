namespace Ojt.Domain.Entities;

/// <summary>Bảng sinh_vien — kế thừa 1-1 từ nguoi_dung.</summary>
public class SinhVien : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }

    /// <summary>Ngành đào tạo theo danh mục nganh (tên hiển thị ưu tiên từ bảng này, NganhHoc giữ text cũ).</summary>
    public string? MaNganh { get; set; }
    public string? HeDaoTao { get; set; }
    public decimal? DiemTichLuy { get; set; }
    public string? UrlCv { get; set; }
    public string? UrlAnhThe { get; set; }
    public string? GhiChu { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
    public Nganh? Nganh { get; set; }
}

/// <summary>Bảng giang_vien — kế thừa 1-1 từ nguoi_dung.</summary>
public class GiangVien : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoGiangVien { get; set; } = string.Empty;
    public string? HocVi { get; set; }
    public string? BoMon { get; set; }
    public string? ChuyenMon { get; set; }
    public string? ChucVu { get; set; }
    public int? SoSinhVienToiDa { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
}

/// <summary>Bảng giao_vu — kế thừa 1-1 từ nguoi_dung.</summary>
public class GiaoVu : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoCanBo { get; set; } = string.Empty;
    public string? BoPhan { get; set; }
    public string? ChucVu { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
}
