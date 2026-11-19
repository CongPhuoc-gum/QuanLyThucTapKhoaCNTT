using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Bộ lọc danh sách phiên thực tập.</summary>
public class PhienOjtQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? MaSinhVien { get; set; }
    public string? MaGiangVien { get; set; }
    public string? MaDoanhNghiep { get; set; }
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
}

/// <summary>Giáo vụ tạo phiên thực tập sau khi sinh viên được doanh nghiệp tiếp nhận (P3.1).</summary>
public class TaoPhienOjtRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sinh viên không được để trống.")]
    public string MaSinhVien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doanh nghiệp không được để trống.")]
    public string MaDoanhNghiep { get; set; } = string.Empty;

    public string? MaNhanVien { get; set; }
    public string? MaGiangVien { get; set; }

    /// <summary>Hồ sơ ứng tuyển nguồn (tùy chọn).</summary>
    public string? MaHoSoUngTuyen { get; set; }

    [MaxLength(100, ErrorMessage = "Vị trí thực tập tối đa 100 ký tự.")]
    public string? ViTriThucTap { get; set; }

    public DateOnly? NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Sửa phiên thực tập: không cho đổi đợt và sinh viên.</summary>
public class SuaPhienOjtRequest
{
    [Required(ErrorMessage = "Doanh nghiệp không được để trống.")]
    public string MaDoanhNghiep { get; set; } = string.Empty;

    public string? MaNhanVien { get; set; }
    public string? MaGiangVien { get; set; }

    [MaxLength(100, ErrorMessage = "Vị trí thực tập tối đa 100 ký tự.")]
    public string? ViTriThucTap { get; set; }

    public DateOnly? NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Đổi trạng thái phiên: hoàn thành / rút / bảo lưu / ngừng.</summary>
public class DoiTrangThaiPhienRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public string TrangThai { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? LyDoNghi { get; set; }

    public DateOnly? NgayNghi { get; set; }
}

public class PhienOjtResponse
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }

    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? EmailSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? NganhHoc { get; set; }

    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? TenDoanhNghiep { get; set; }

    public string? MaNhanVien { get; set; }
    public string? TenNhanVien { get; set; }

    public string? MaGiangVien { get; set; }
    public string? TenGiangVien { get; set; }

    public string? MaHoSoUngTuyen { get; set; }
    public string? ViTriThucTap { get; set; }
    public DateOnly? NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string? LyDoNghi { get; set; }
    public DateOnly? NgayNghi { get; set; }
    public string? GhiChu { get; set; }

    public int SoNhatKy { get; set; }
    public int SoBaiNop { get; set; }

    public DateTime NgayTao { get; set; }
}
