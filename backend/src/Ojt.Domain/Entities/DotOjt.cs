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
    public DateOnly? NgayCongBoDiem { get; set; }

    /// <summary>
    /// Hạn nộp điểm cuối cùng của đợt: tự tính = NgayKetThuc + 1 tháng (NgayKetThuc mặc định =
    /// NgayBatDau + 5 tháng học phần, nên hạn = ngày bắt đầu môn học + 6 tháng). Quá hạn này thì
    /// chặn nhập/chấm điểm (không chặn khóa công bố). KHÔNG có thời gian thực tập cấp đợt —
    /// mỗi sinh viên thực tập lệch nhau, thời gian nằm ở từng phiên OJT.
    /// </summary>
    public DateTime? HanNopDiem { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiDotOjt.ChuanBi;

    /// <summary>Tỉ lệ điểm DN/GV, tổng phải bằng 100 (CHECK chk_dot_ojt_trong_so).</summary>
    public short TrongSoDiemDoanhNghiep { get; set; } = 30;
    public short TrongSoGiangVien { get; set; } = 70;

    /// <summary>Học phần QLDT gắn cố định với đợt (HKDN / TTTN / TTCM). Mỗi đợt 1 học phần.</summary>
    public string? MaHocPhan { get; set; }
    public HocPhan? HocPhanLienKet { get; set; }

    public string? NguoiTao { get; set; }
    public string? GhiChu { get; set; }
}
