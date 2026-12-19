namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng bieu_mau — danh mục biểu mẫu báo cáo (PL.04–PL.07, BM.05).
/// Lưu link ngoài và/hoặc file tải lên (bytea); bản mẫu gốc (MaDot NULL) được nhân riêng cho từng đợt khi tạo đợt.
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

    /// <summary>Đợt sở hữu biểu mẫu; NULL = mẫu chuẩn dùng chung, có giá trị = bản nhân riêng cho đợt đó.</summary>
    public string? MaDot { get; set; }

    /// <summary>Mục biểu mẫu (HKDN/TTTN/TTCM…); NULL = dùng cho mọi mục.</summary>
    public string? MaMuc { get; set; }

    /// <summary>Tên file tải lên (hiển thị/tải xuống); NULL khi biểu mẫu chỉ có link ngoài.</summary>
    public string? TenFile { get; set; }

    /// <summary>Content-Type của file tải lên (vd. application/vnd.openxmlformats-officedocument.wordprocessingml.document).</summary>
    public string? ContentType { get; set; }

    /// <summary>Kích thước file tải lên (byte).</summary>
    public long? KichThuoc { get; set; }

    /// <summary>Nội dung file tải lên (bytea khi chưa bật MinIO, tối đa 5 MB như quy ước upload của hệ thống).</summary>
    public byte[]? DuLieu { get; set; }

    /// <summary>Object key trên MinIO/S3 khi dùng object storage (null khi lưu bytea trong DB).</summary>
    public string? FileKey { get; set; }
}
