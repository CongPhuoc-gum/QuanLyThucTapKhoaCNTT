namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng ky_nang — kỹ năng của sinh viên theo danh mục (P3.7).
/// UNIQUE (MaSinhVien, MaDanhMucKyNang) là ràng buộc toàn phần ở DB.
/// </summary>
public class KyNang : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDanhMucKyNang { get; set; } = string.Empty;

    /// <summary>Mức độ thành thạo 1–10.</summary>
    public short? MucDo { get; set; }

    /// <summary>Số năm kinh nghiệm, numeric(3,1) nên tối đa 99.9.</summary>
    public decimal? SoNamKinhNghiem { get; set; }

    public string? MoTa { get; set; }

    public SinhVien? SinhVien { get; set; }
    public DanhMucKyNang? DanhMucKyNang { get; set; }
}
