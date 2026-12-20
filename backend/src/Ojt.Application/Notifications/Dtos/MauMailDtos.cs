namespace Ojt.Application.Notifications.Dtos;

/// <summary>Một mẫu mail nghiệp vụ dùng chung cho form gửi thông báo (Giáo vụ/TBM/GVHD chọn mẫu rồi sửa biến).</summary>
public class MauMailResponse
{
    public string MaMau { get; set; } = string.Empty;
    public string TenMau { get; set; } = string.Empty;

    /// <summary>Nhóm đối tượng nhận chủ yếu: SinhVien | GiangVien | DoanhNghiep | CaNhan.</summary>
    public string NhomNguoiNhan { get; set; } = string.Empty;

    public string TieuDeMau { get; set; } = string.Empty;
    public string NoiDungMau { get; set; } = string.Empty;

    /// <summary>Trang đích mặc định trong hệ thống (đường dẫn tương đối).</summary>
    public string? UrlMacDinh { get; set; }

    /// <summary>Các biến có thể điền: {TenNguoiNhan}, {TenDot}, {TenDoanhNghiep}, {ThoiGian}, {TieuDeLich}…</summary>
    public List<string> BienDung { get; set; } = new();
}
