namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng bieu_mau — danh mục biểu mẫu báo cáo (PL.04–PL.07, BM.05).
/// Giai đoạn này chỉ lưu link ngoài + ghi chú, chưa upload file.
/// </summary>
public class BieuMau : BaseEntity, IDeleteAuditable
{
    public string TenBieuMau { get; set; } = string.Empty;

    /// <summary>KeHoach / NhatKy / BaoCao / DanhGiaDn / GiayGioiThieu (CHECK constraint).</summary>
    public string Loai { get; set; } = string.Empty;

    /// <summary>Link ngoài tới biểu mẫu do Khoa cung cấp (NULLABLE).</summary>
    public string? FileUrl { get; set; }

    public string? GhiChu { get; set; }
    public int ThuTu { get; set; }
}
