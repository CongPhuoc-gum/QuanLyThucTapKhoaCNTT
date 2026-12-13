using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Bộ lọc lịch nộp báo cáo.</summary>
public class LichBaoCaoQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? Loai { get; set; }
    public bool? DaKhoa { get; set; }
}

/// <summary>Giáo vụ tạo lịch nộp báo cáo cho một đợt (P3.4).</summary>
public class TaoLichBaoCaoRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    /// <summary>DeCuong / NhatKy / BieuMauKy / BaoCao.</summary>
    [Required(ErrorMessage = "Loại lịch không được để trống.")]
    public string Loai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file mẫu tối đa 255 ký tự.")]
    public string? FileMauUrl { get; set; }

    /// <summary>Biểu mẫu gắn với lịch (FK bieu_mau, nullable) — ưu tiên hơn FileMauUrl khi có.</summary>
    public string? MaBieuMau { get; set; }

    public DateOnly? NgayBatDauNop { get; set; }

    /// <summary>Hạn nộp (bắt buộc).</summary>
    public DateTime HanNop { get; set; }

    public bool BatBuoc { get; set; } = true;
}

/// <summary>
/// GVHD tạo lịch riêng cho nhóm của mình (Đợt 2A): giống lịch chung nhưng KHÔNG nhận MaGiangVien —
/// service tự lấy từ hồ sơ GV đăng nhập; hạn không được muộn hơn mốc chung cùng loại.
/// </summary>
public class TaoLichCaNhanRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Loại lịch không được để trống.")]
    public string Loai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file mẫu tối đa 255 ký tự.")]
    public string? FileMauUrl { get; set; }

    public string? MaBieuMau { get; set; }

    public DateOnly? NgayBatDauNop { get; set; }

    public DateTime HanNop { get; set; }

    public bool BatBuoc { get; set; } = true;
}

/// <summary>Sửa lịch nộp (không cho đổi đợt).</summary>
public class SuaLichBaoCaoRequest
{
    /// <summary>DeCuong / NhatKy / BieuMauKy / BaoCao.</summary>
    [Required(ErrorMessage = "Loại lịch không được để trống.")]
    public string Loai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file mẫu tối đa 255 ký tự.")]
    public string? FileMauUrl { get; set; }

    public string? MaBieuMau { get; set; }

    public DateOnly? NgayBatDauNop { get; set; }

    public DateTime HanNop { get; set; }

    public bool BatBuoc { get; set; } = true;
}

/// <summary>Khóa / mở khóa lịch nộp.</summary>
public class DoiKhoaLichBaoCaoRequest
{
    public bool DaKhoa { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class LichBaoCaoResponse
{
    public string MaLich { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string Loai { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? FileMauUrl { get; set; }
    public string? MaGiangVien { get; set; }
    public string? TenGiangVien { get; set; }
    public string? MaBieuMau { get; set; }
    public string? TenBieuMau { get; set; }
    public DateOnly? NgayBatDauNop { get; set; }
    public DateTime HanNop { get; set; }
    public bool BatBuoc { get; set; }
    public bool DaKhoa { get; set; }

    /// <summary>Đã quá hạn nộp tại thời điểm trả dữ liệu.</summary>
    public bool QuaHan { get; set; }

    public int SoBaiNop { get; set; }
    public string? NguoiTao { get; set; }
    public DateTime NgayTao { get; set; }
}
