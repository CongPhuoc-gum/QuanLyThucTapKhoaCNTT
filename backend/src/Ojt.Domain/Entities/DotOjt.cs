namespace Ojt.Domain.Entities;

/// <summary>Bảng dot_ojt — đợt thực tập tốt nghiệp (P2.1).</summary>
public class DotOjt : BaseEntity, IDeleteAuditable
{
    public string TenDot { get; set; } = string.Empty;
    public string HocKy { get; set; } = string.Empty;
    public string NamHoc { get; set; } = string.Empty;

    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public DateOnly? HanUngTuyen { get; set; }
    public DateOnly? NgayChotDanhSach { get; set; }
    public DateOnly? NgayBatDauThucTap { get; set; }
    public DateOnly? NgayKetThucThucTap { get; set; }
    public DateOnly? NgayCongBoDiem { get; set; }

    /// <summary>Hạn nộp điểm của đợt (Đợt 3A): quá hạn này thì chặn nhập/chấm điểm (không chặn khóa công bố).</summary>
    public DateTime? HanNopDiem { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiDotOjt.ChuanBi;

    /// <summary>Tỉ lệ điểm DN/GV, tổng phải bằng 100 (CHECK chk_dot_ojt_trong_so).</summary>
    public short TrongSoDiemDoanhNghiep { get; set; } = 30;
    public short TrongSoGiangVien { get; set; } = 70;

    public string? NguoiTao { get; set; }
    public string? GhiChu { get; set; }
}
