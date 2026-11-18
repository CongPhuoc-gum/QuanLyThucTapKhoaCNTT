using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Bộ lọc tờ trình doanh nghiệp ngoài.</summary>
public class ToTrinhDnNgoaiQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? TrangThaiDuyet { get; set; }
    public string? TuKhoa { get; set; }
}

/// <summary>Sinh viên khai biểu mẫu doanh nghiệp ngoài liên kết (P3.6).</summary>
public class TaoToTrinhDnNgoaiRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên doanh nghiệp không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên doanh nghiệp tối đa 150 ký tự.")]
    public string TenDoanhNghiep { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Mã số thuế tối đa 15 ký tự.")]
    public string? MaSoThue { get; set; }

    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string? DiaChi { get; set; }

    [MaxLength(100, ErrorMessage = "Lĩnh vực tối đa 100 ký tự.")]
    public string? LinhVuc { get; set; }

    [MaxLength(100, ErrorMessage = "Vị trí thực tập tối đa 100 ký tự.")]
    public string? ViTriThucTap { get; set; }

    [MaxLength(100, ErrorMessage = "Người hướng dẫn tối đa 100 ký tự.")]
    public string? NguoiHuongDan { get; set; }

    [MaxLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự.")]
    public string? ChucVuNguoiHuongDan { get; set; }

    [MaxLength(100, ErrorMessage = "Email người hướng dẫn tối đa 100 ký tự.")]
    [EmailAddress(ErrorMessage = "Email người hướng dẫn không hợp lệ.")]
    public string? EmailNguoiHuongDan { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    public string? SoDienThoaiNguoiHuongDan { get; set; }

    [MaxLength(1000, ErrorMessage = "Lý do chọn tối đa 1000 ký tự.")]
    public string? LyDoChon { get; set; }
}

/// <summary>Sinh viên sửa tờ trình khi còn chờ duyệt.</summary>
public class SuaToTrinhDnNgoaiRequest
{
    [Required(ErrorMessage = "Tên doanh nghiệp không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên doanh nghiệp tối đa 150 ký tự.")]
    public string TenDoanhNghiep { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Mã số thuế tối đa 15 ký tự.")]
    public string? MaSoThue { get; set; }

    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string? DiaChi { get; set; }

    [MaxLength(100, ErrorMessage = "Lĩnh vực tối đa 100 ký tự.")]
    public string? LinhVuc { get; set; }

    [MaxLength(100, ErrorMessage = "Vị trí thực tập tối đa 100 ký tự.")]
    public string? ViTriThucTap { get; set; }

    [MaxLength(100, ErrorMessage = "Người hướng dẫn tối đa 100 ký tự.")]
    public string? NguoiHuongDan { get; set; }

    [MaxLength(100, ErrorMessage = "Chức vụ tối đa 100 ký tự.")]
    public string? ChucVuNguoiHuongDan { get; set; }

    [MaxLength(100, ErrorMessage = "Email người hướng dẫn tối đa 100 ký tự.")]
    [EmailAddress(ErrorMessage = "Email người hướng dẫn không hợp lệ.")]
    public string? EmailNguoiHuongDan { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    public string? SoDienThoaiNguoiHuongDan { get; set; }

    [MaxLength(1000, ErrorMessage = "Lý do chọn tối đa 1000 ký tự.")]
    public string? LyDoChon { get; set; }
}

/// <summary>Giáo vụ kiểm tra và duyệt / từ chối tờ trình.</summary>
public class DuyetToTrinhRequest
{
    public bool Duyet { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú kiểm tra tối đa 500 ký tự.")]
    public string? GhiChuKiemTra { get; set; }

    /// <summary>Gắn với doanh nghiệp đã có; để trống thì hệ thống tự tạo từ thông tin tờ trình.</summary>
    public string? MaDoanhNghiep { get; set; }
}

public class ToTrinhDnNgoaiResponse
{
    public string MaToTrinh { get; set; } = string.Empty;

    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }

    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }

    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? MaSoThue { get; set; }
    public string? DiaChi { get; set; }
    public string? LinhVuc { get; set; }
    public string? ViTriThucTap { get; set; }
    public string? NguoiHuongDan { get; set; }
    public string? ChucVuNguoiHuongDan { get; set; }
    public string? EmailNguoiHuongDan { get; set; }
    public string? SoDienThoaiNguoiHuongDan { get; set; }
    public string? LyDoChon { get; set; }

    public string TrangThaiDuyet { get; set; } = string.Empty;
    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? GhiChuKiemTra { get; set; }

    public string? MaDoanhNghiep { get; set; }
    public string? TenDoanhNghiepDaTao { get; set; }

    public DateTime NgayTao { get; set; }
}
