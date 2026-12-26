namespace Ojt.Domain.Entities;

/// <summary>Bảng chung_chi_ngoai_ngu — chứng chỉ ngoại ngữ trong hồ sơ sinh viên (P3.7).</summary>
public class ChungChiNgoaiNgu : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;

    public string? TenChungChi { get; set; }
    public string? NgonNgu { get; set; }

    /// <summary>Điểm chứng chỉ, numeric(4,2) nên tối đa 99.99.</summary>
    public decimal? SoDiem { get; set; }

    public string? CapDo { get; set; }
    public DateOnly? NgayCap { get; set; }
    public DateOnly? NgayHetHan { get; set; }
    public string? NoiCap { get; set; }
    public string? UrlFileScan { get; set; }

    /// <summary>File scan đính kèm thật (ảnh/PDF ≤4MB, bytea) — bằng chứng để xác minh.</summary>
    public string? TenFileScan { get; set; }
    public string? ContentTypeFileScan { get; set; }
    public byte[]? DuLieuFileScan { get; set; }

    /// <summary>ChoXacMinh / DaXacMinh / TuChoi.</summary>
    public string TrangThaiXacMinh { get; set; } = Constants.TrangThaiXacMinhChungChi.ChoXacMinh;

    public string? NguoiXacMinh { get; set; }
    public string? GhiChu { get; set; }

    public SinhVien? SinhVien { get; set; }
}
