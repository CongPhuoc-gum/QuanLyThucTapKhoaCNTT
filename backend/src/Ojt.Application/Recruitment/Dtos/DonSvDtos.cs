using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Sinh viên tạo đơn đổi chỗ / làm thêm DN thứ 2.</summary>
public class TaoDonSvRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    /// <summary>DoiCho / LamThemDNThu2.</summary>
    [Required(ErrorMessage = "Loại đơn không được để trống.")]
    public string LoaiDon { get; set; } = string.Empty;

    /// <summary>Tin đích ở doanh nghiệp mới (bắt buộc với DoiCho; LamThemDNThu2 dùng tin này hoặc TenDnMoi).</summary>
    public string? MaBaiDnMoi { get; set; }

    /// <summary>Tên DN đích dạng text khi chưa có tin (chỉ LamThemDNThu2).</summary>
    [MaxLength(150, ErrorMessage = "Tên doanh nghiệp mới tối đa 150 ký tự.")]
    public string? TenDnMoi { get; set; }

    [Required(ErrorMessage = "Lý do không được để trống.")]
    [MaxLength(1000, ErrorMessage = "Lý do tối đa 1000 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}

/// <summary>Bộ lọc danh sách đơn SV.</summary>
public class DonSvQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? LoaiDon { get; set; }
    public string? TrangThai { get; set; }
    public string? MaDot { get; set; }
}

public class DonSvResponse
{
    public string MaDon { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string LoaiDon { get; set; } = string.Empty;
    public string? MaPhienHienTai { get; set; }
    public string? MaBaiDnMoi { get; set; }
    public string? TenViTriDnMoi { get; set; }
    public string? TenDnMoi { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public string? MaNguoiDuyet { get; set; }
    public string? HoTenNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }

    /// <summary>Thông báo kết quả xử lý đặc biệt (vd. duyệt đơn chỉ khai tên DN) — chỉ có khi trả từ thao tác duyệt.</summary>
    public string? ThongBaoKetQua { get; set; }

    public DateTime NgayTao { get; set; }
}

/// <summary>Từ chối đơn SV (bắt buộc lý do).</summary>
public class TuChoiDonSvRequest
{
    [Required(ErrorMessage = "Lý do từ chối không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}
