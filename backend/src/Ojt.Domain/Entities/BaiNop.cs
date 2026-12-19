namespace Ojt.Domain.Entities;

/// <summary>Bảng bai_nop — bài nộp theo lịch, hỗ trợ nhiều phiên bản (P3.5).</summary>
public class BaiNop : BaseEntity, IDeleteAuditable
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaLich { get; set; } = string.Empty;

    /// <summary>Số phiên bản tăng dần trong cùng (MaPhien, MaLich).</summary>
    public int PhienBan { get; set; } = 1;

    /// <summary>Đánh dấu phiên bản đang có hiệu lực.</summary>
    public bool LaPhienBanHienTai { get; set; } = true;

    public string? TenGocFile { get; set; }
    public string? UrlFile { get; set; }

    /// <summary>Content-Type của file tải lên kèm bài nộp.</summary>
    public string? ContentType { get; set; }

    /// <summary>Nội dung file tải lên (bytea, tối đa 5 MB); null khi SV chỉ ghi đường dẫn ngoài.</summary>
    public byte[]? DuLieu { get; set; }

    /// <summary>Object key trên MinIO/S3 khi dùng object storage (null khi lưu bytea trong DB).</summary>
    public string? FileKey { get; set; }
    public DateTime NgayNop { get; set; } = DateTime.UtcNow;

    /// <summary>DungHan / Muon / Khoa (CHECK constraint).</summary>
    public string TrangThaiNop { get; set; } = Constants.TrangThaiNopBai.DungHan;

    public string TrangThaiDuyet { get; set; } = Constants.TrangThaiDuyetBaiNop.ChoDuyet;

    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? NhanXet { get; set; }

    /// <summary>Điểm bài nộp do giảng viên/mentor chấm (0–10).</summary>
    public decimal? Diem { get; set; }
    public string? NguoiCham { get; set; }
    public DateTime? NgayCham { get; set; }

    public PhienOjt? PhienOjt { get; set; }
    public LichBaoCao? LichBaoCao { get; set; }
}
