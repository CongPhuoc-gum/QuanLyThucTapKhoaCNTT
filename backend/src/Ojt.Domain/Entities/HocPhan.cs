namespace Ojt.Domain.Entities;

/// <summary>Bảng hoc_phan — học phần sinh viên đăng ký theo đợt (HKDN / TTTN).</summary>
public class HocPhan : BaseEntity, IDeleteAuditable
{
    public string TenHocPhan { get; set; } = string.Empty;

    /// <summary>HocKyDoanhNghiep / ThucTapTotNghiep (CHECK constraint bảng hoc_phan).</summary>
    public string LoaiMon { get; set; } = Constants.LoaiHocPhan.HocKyDoanhNghiep;

    public string? HocKy { get; set; }
    public string? NamHoc { get; set; }
    public short? SoTinChi { get; set; }
    public string? MoTa { get; set; }
}
