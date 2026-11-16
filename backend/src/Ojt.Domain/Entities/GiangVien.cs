namespace Ojt.Domain.Entities;

public class GiangVien : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoGiangVien { get; set; } = string.Empty;
    public string? HocVi { get; set; }
    public string? BoMon { get; set; }
    public string? ChuyenMon { get; set; }
    public int? SoSinhVienToiDa { get; set; }

    public virtual NguoiDung NguoiDung { get; set; } = null!;
}
