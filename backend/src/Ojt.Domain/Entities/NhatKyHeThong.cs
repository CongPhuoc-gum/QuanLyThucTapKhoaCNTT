namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng nhat_ky_he_thong — audit log. Không có soft delete (không xoá log).
/// </summary>
public class NhatKyHeThong
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string? MaNguoiDung { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string TenBang { get; set; } = string.Empty;
    public string MaBanGhi { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? GiaTriCu { get; set; }
    public string? GiaTriMoi { get; set; }
    public string? DiaChiIp { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
}
