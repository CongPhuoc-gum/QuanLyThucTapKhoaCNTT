namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng muc_bieu_mau — mục chứa biểu mẫu theo loại đợt/học phần
/// (HKDN, TTTN, TTCM…; giáo vụ tạo thêm mục mới khi Khoa có đợt thực tập mới).
/// </summary>
public class MucBieuMau : BaseEntity, IDeleteAuditable
{
    public string TenMuc { get; set; } = string.Empty;

    /// <summary>Loại học phần tương ứng (HocKyDoanhNghiep / ThucTapTotNghiep / TTCM…); null = không gắn loại.</summary>
    public string? LoaiMon { get; set; }

    public string? MoTa { get; set; }
    public int ThuTu { get; set; }
}
