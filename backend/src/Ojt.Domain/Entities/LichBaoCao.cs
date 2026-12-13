namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng lich_bao_cao — lịch nộp báo cáo theo đợt (P3.4).
/// Mốc chung (MaGiangVien NULL) duy nhất theo (MaDot, Loai); lịch riêng của GVHD thêm theo nhóm của GV.
/// </summary>
public class LichBaoCao : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;

    /// <summary>NULL = mốc chung của đợt; có giá trị = lịch riêng của giảng viên hướng dẫn đó.</summary>
    public string? MaGiangVien { get; set; }

    /// <summary>Biểu mẫu gắn với lịch này (FK bieu_mau, nullable).</summary>
    public string? MaBieuMau { get; set; }

    /// <summary>DeCuong / NhatKy / BieuMauKy / BaoCao (CHECK constraint).</summary>
    public string Loai { get; set; } = string.Empty;

    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? FileMauUrl { get; set; }
    public DateOnly? NgayBatDauNop { get; set; }

    /// <summary>Hạn nộp (timestamptz) — nộp sau mốc này bị đánh dấu Muon.</summary>
    public DateTime HanNop { get; set; }

    public bool BatBuoc { get; set; } = true;
    public bool DaKhoa { get; set; }
    public string? NguoiTao { get; set; }

    public DotOjt? DotOjt { get; set; }
    public GiangVien? GiangVien { get; set; }
    public BieuMau? BieuMau { get; set; }
}
