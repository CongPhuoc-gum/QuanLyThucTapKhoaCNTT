using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Bộ lọc bài nộp.</summary>
public class BaiNopQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaPhien { get; set; }
    public string? MaLich { get; set; }
    public string? TrangThaiNop { get; set; }
    public string? TrangThaiDuyet { get; set; }
    public bool? LaPhienBanHienTai { get; set; }

    /// <summary>true = chỉ bài chưa chấm (diem null); false = chỉ bài đã chấm.</summary>
    public bool? ChuaCham { get; set; }
}

/// <summary>Sinh viên nộp bài theo lịch; mỗi lần nộp là một phiên bản (P3.5).</summary>
public class TaoBaiNopRequest
{
    [Required(ErrorMessage = "Phiên thực tập không được để trống.")]
    public string MaPhien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lịch nộp không được để trống.")]
    public string MaLich { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên file không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên file tối đa 150 ký tự.")]
    public string TenGocFile { get; set; } = string.Empty;

    /// <summary>Đường dẫn file ngoài (tùy chọn khi đã tải file lên qua endpoint file của bài nộp).</summary>
    [MaxLength(255, ErrorMessage = "Đường dẫn file tối đa 255 ký tự.")]
    public string? UrlFile { get; set; }
}

/// <summary>Nội dung file bài nộp để controller trả tải xuống.</summary>
public class FileBaiNopResult
{
    public required byte[] DuLieu { get; init; }
    public required string TenFile { get; init; }
    public required string ContentType { get; init; }
}

/// <summary>Giảng viên/mentor chấm điểm bài nộp (0–10) và nhận xét — không còn bước duyệt.</summary>
public class ChamBaiNopRequest
{
    [Range(0, 10, ErrorMessage = "Điểm phải nằm trong khoảng 0 đến 10.")]
    public decimal Diem { get; set; }

    [MaxLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string? NhanXet { get; set; }
}

public class BaiNopResponse
{
    public string MaBaiNop { get; set; } = string.Empty;
    public string MaPhien { get; set; } = string.Empty;
    public string MaLich { get; set; } = string.Empty;
    public string? TenLich { get; set; }
    public string? LoaiLich { get; set; }

    public int PhienBan { get; set; }
    public bool LaPhienBanHienTai { get; set; }
    public string? TenGocFile { get; set; }
    public string? UrlFile { get; set; }

    /// <summary>Có file tải lên trong hệ thống (tải qua endpoint file của bài nộp).</summary>
    public bool CoFile { get; set; }
    public DateTime NgayNop { get; set; }

    public string TrangThaiNop { get; set; } = string.Empty;
    public string TrangThaiDuyet { get; set; } = string.Empty;

    /// <summary>Giữ để tương thích dữ liệu cũ; từ nay bài nộp không còn bước duyệt.</summary>
    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? NhanXet { get; set; }

    /// <summary>Điểm bài nộp (0–10) do giảng viên/mentor chấm.</summary>
    public decimal? Diem { get; set; }
    public string? NguoiCham { get; set; }
    public DateTime? NgayCham { get; set; }

    public string? MaSinhVien { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }

    public DateTime NgayTao { get; set; }
}
