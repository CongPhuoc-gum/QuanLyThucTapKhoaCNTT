namespace Ojt.Domain.Entities;

/// <summary>Bảng danh_muc_ky_nang — danh mục kỹ năng dùng cho yêu cầu tuyển dụng và hồ sơ SV.</summary>
public class DanhMucKyNang : BaseEntity, IDeleteAuditable
{
    public string TenKyNang { get; set; } = string.Empty;
    public string? NhomKyNang { get; set; }
    public string? MoTa { get; set; }
    public bool DangHoatDong { get; set; } = true;
}
