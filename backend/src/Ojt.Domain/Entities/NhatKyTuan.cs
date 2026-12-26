namespace Ojt.Domain.Entities;

/// <summary>Bảng nhat_ky_tuan — nhật ký thực tập theo tuần, mentor duyệt trước (P3.2, P3.3).</summary>
public class NhatKyTuan : BaseEntity, IDeleteAuditable
{
    /// <summary>Phiên thực tập (FK phien_ojt). UNIQUE cùng Tuan.</summary>
    public string MaPhien { get; set; } = string.Empty;

    /// <summary>Tuần thực tập, 1–20 (CHECK constraint).</summary>
    public int Tuan { get; set; }

    public DateTime? NgayNop { get; set; }
    public string? NoiDungCongViec { get; set; }

    /// <summary>Cột DB là thanh_tich_duoc_duoc (giữ nguyên tên theo schema).</summary>
    public string? ThanhTichDuoc { get; set; }

    public string? VanDeKhoKhan { get; set; }
    public string? KeHoachTuanSau { get; set; }
    public string? UrlFileKy { get; set; }

    /// <summary>File đính kèm nhật ký (ảnh/PDF ≤4MB, bytea) — bằng chứng công việc của tuần.</summary>
    public string? TenFileDinhKem { get; set; }
    public string? ContentTypeFileDinhKem { get; set; }
    public byte[]? DuLieuFileDinhKem { get; set; }

    public string TrangThaiDuyet { get; set; } = Constants.TrangThaiDuyetNhatKy.ChoDuyet;

    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }

    /// <summary>Điểm mentor đánh giá (1–10).</summary>
    public short? DanhGiaMentor { get; set; }

    public string? NhanXetMentor { get; set; }

    /// <summary>Điểm giảng viên đánh giá (1–10) — chỉ mang tính tổng hợp, không duyệt lại.</summary>
    public short? DanhGiaGiangVien { get; set; }

    public string? NhanXetGiangVien { get; set; }

    /// <summary>GVHD duyệt thay mentor khi mentor quá hạn.</summary>
    public bool LaDuyetThay { get; set; }

    public string? LyDoDuyetThay { get; set; }

    public PhienOjt? PhienOjt { get; set; }
}
