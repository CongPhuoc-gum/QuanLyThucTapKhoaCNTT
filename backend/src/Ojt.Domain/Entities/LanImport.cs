namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng lan_import — log mỗi lần nhập dữ liệu hàng loạt.
/// Lưu ý: bảng này chỉ có da_xoa + ngay_thuc_hien (không có ngay_tao/ngay_sua).
/// </summary>
public class LanImport : IDeleteAuditable
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string TenFile { get; set; } = string.Empty;
    public string LoaiDuLieu { get; set; } = string.Empty;
    public int TongSoDong { get; set; }
    public int ThanhCong { get; set; }
    public int ThatBai { get; set; }
    public string? FileKetQua { get; set; }
    public string? NguoiThucHien { get; set; }
    public DateTime NgayThucHien { get; set; } = DateTime.UtcNow;
    public bool DaXoa { get; set; }
}
