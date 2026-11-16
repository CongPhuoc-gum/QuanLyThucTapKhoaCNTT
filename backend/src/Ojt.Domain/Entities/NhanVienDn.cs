namespace Ojt.Domain.Entities;

public class NhanVienDn : BaseEntity, IDeleteAuditable
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? ChucDanh { get; set; }
    public string? BoPhan { get; set; }
    public int? NamKinhNghiem { get; set; }
    public int? SoSinhVienHuongDanToiDa { get; set; }
    public string? TrangThaiHuongDan { get; set; }

    public virtual DoanhNghiep DoanhNghiep { get; set; } = null!;
}
