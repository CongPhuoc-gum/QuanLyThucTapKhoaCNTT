namespace Ojt.Domain.Entities;

/// <summary>Bảng hoc_phan — học phần sinh viên đăng ký theo đợt (HKDN / TTTN).</summary>
public class HocPhan : BaseEntity, IDeleteAuditable
{
    public string TenHocPhan { get; set; } = string.Empty;

    /// <summary>HocKyDoanhNghiep / ThucTapTotNghiep (CHECK constraint bảng hoc_phan).</summary>
    public string LoaiMon { get; set; } = Constants.LoaiHocPhan.HocKyDoanhNghiep;

    public string? HocKy { get; set; }
    public string? NamHoc { get; set; }

    /// <summary>Mã học phần trên hệ thống quản lý đào tạo (QLDT), vd. 5505333.</summary>
    public string? MaQldt { get; set; }

    /// <summary>Mã học phần trong chương trình đào tạo (CTĐT), vd. KD505133.</summary>
    public string? MaCtdt { get; set; }

    /// <summary>Khoa áp dụng học phần, vd. CNTT.</summary>
    public string? KhoaApDung { get; set; }

    public short? SoTinChi { get; set; }
    public string? MoTa { get; set; }

    /// <summary>Ngày hiệu lực của lớp học phần trên QLDT (Phòng Đào tạo công bố) — mốc dưới của ngày bắt đầu đợt.</summary>
    public DateOnly? NgayHieuLuc { get; set; }
}
