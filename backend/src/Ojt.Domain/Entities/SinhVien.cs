namespace Ojt.Domain.Entities;

public class SinhVien : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }
    public string? HeDaoTao { get; set; }
    public decimal? DiemTichLuy { get; set; }
    public string? UrlCv { get; set; }
    public string? UrlAnhThe { get; set; }
    public string? GhiChu { get; set; }

    public virtual NguoiDung NguoiDung { get; set; } = null!;
}
