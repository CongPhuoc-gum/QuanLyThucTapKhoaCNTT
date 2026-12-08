using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Bộ lọc danh sách đợt thực tập.</summary>
public class DotOjtQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? TrangThai { get; set; }
    public string? NamHoc { get; set; }
    public string? TuKhoa { get; set; }
}

public class TaoDotOjtRequest
{
    [Required(ErrorMessage = "Tên đợt không được để trống.")]
    [MaxLength(100, ErrorMessage = "Tên đợt tối đa 100 ký tự.")]
    public string TenDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Học kỳ không được để trống.")]
    [MaxLength(10, ErrorMessage = "Học kỳ tối đa 10 ký tự.")]
    public string HocKy { get; set; } = string.Empty;

    [Required(ErrorMessage = "Năm học không được để trống.")]
    [MaxLength(10, ErrorMessage = "Năm học tối đa 10 ký tự.")]
    public string NamHoc { get; set; } = string.Empty;

    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public DateOnly? HanUngTuyen { get; set; }
    public DateOnly? NgayChotDanhSach { get; set; }
    public DateOnly? NgayBatDauThucTap { get; set; }
    public DateOnly? NgayKetThucThucTap { get; set; }
    public DateOnly? NgayCongBoDiem { get; set; }

    /// <summary>Tỉ lệ điểm doanh nghiệp (mặc định 30).</summary>
    public short TrongSoDiemDoanhNghiep { get; set; } = 30;

    /// <summary>Tỉ lệ điểm giảng viên (mặc định 70).</summary>
    public short TrongSoGiangVien { get; set; } = 70;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class SuaDotOjtRequest : TaoDotOjtRequest
{
}

public class DoiTrangThaiDotRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public string TrangThai { get; set; } = string.Empty;
}

public class DotOjtResponse
{
    public string MaDot { get; set; } = string.Empty;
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
    public string TrangThai { get; set; } = string.Empty;
    public short TrongSoDiemDoanhNghiep { get; set; }
    public short TrongSoGiangVien { get; set; }
    public string? GhiChu { get; set; }
    public int SoBaiTuyenDung { get; set; }

    /// <summary>Số sinh viên đã đăng ký Học kỳ doanh nghiệp trong đợt.</summary>
    public int SoDangKyHocKyDoanhNghiep { get; set; }

    /// <summary>Số sinh viên đã đăng ký Thực tập tốt nghiệp trong đợt.</summary>
    public int SoDangKyThucTapTotNghiep { get; set; }

    public DateTime NgayTao { get; set; }
}
