namespace Ojt.Domain.Entities;

public class GiaoVu : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaSoCanBo { get; set; } = string.Empty;
    public string? BoPhan { get; set; }
    public string? ChucVu { get; set; }

    public virtual NguoiDung NguoiDung { get; set; } = null!;
}
