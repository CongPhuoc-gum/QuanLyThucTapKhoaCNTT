namespace Ojt.Domain.Entities;

/// <summary>Bảng lich_bao_cao — lịch nộp báo cáo theo đợt (P3.4). UNIQUE (MaDot, Loai).</summary>
public class LichBaoCao : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;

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
}
