namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng dang_ky_mon — sinh viên đăng ký một học phần trong một đợt thực tập.
/// Mỗi sinh viên chỉ có một đăng ký còn hiệu lực cho mỗi đợt.
/// </summary>
public class DangKyMon : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaHocPhan { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;

    /// <summary>DaDangKy / DaHuy (CHECK constraint bảng dang_ky_mon).</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiDangKyMon.DaDangKy;

    public SinhVien? SinhVien { get; set; }
    public HocPhan? HocPhan { get; set; }
    public DotOjt? DotOjt { get; set; }
}
