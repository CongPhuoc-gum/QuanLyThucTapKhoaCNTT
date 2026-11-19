namespace Ojt.Domain.Entities;

/// <summary>Bảng kinh_nghiem — kinh nghiệm làm việc trong hồ sơ sinh viên (P3.7).</summary>
public class KinhNghiem : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;

    public string? TenCongTy { get; set; }
    public string? ViTriLamViec { get; set; }
    public string? LinhVuc { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
    public string? MoTaCongViec { get; set; }

    public SinhVien? SinhVien { get; set; }
}
