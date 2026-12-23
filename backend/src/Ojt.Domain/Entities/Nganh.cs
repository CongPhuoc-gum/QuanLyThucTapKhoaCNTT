namespace Ojt.Domain.Entities;

/// <summary>Bảng nganh — danh mục ngành đào tạo của trường (DN tuyển theo ngành, SV thuộc ngành).</summary>
public class Nganh : BaseEntity, IDeleteAuditable
{
    public string TenNganh { get; set; } = string.Empty;

    /// <summary>Tên khoa quản lý ngành (vd. Khoa Công nghệ số); trống = chưa gán khoa.</summary>
    public string? TenKhoa { get; set; }

    public int ThuTu { get; set; }
}
