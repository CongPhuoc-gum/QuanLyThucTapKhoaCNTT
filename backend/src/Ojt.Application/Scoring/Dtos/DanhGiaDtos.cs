using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Scoring.Dtos;

/// <summary>Bộ lọc phiếu đánh giá (dùng chung cho phiếu DN và phiếu GV).</summary>
public class DanhGiaQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? MaPhien { get; set; }
    public string? MaBoRubric { get; set; }
    public string? TrangThai { get; set; }
}

/// <summary>Điểm một tiêu chí khi chấm (thang 0–10).</summary>
public class DiemTieuChiRequest
{
    [Required(ErrorMessage = "Mã tiêu chí không được để trống.")]
    public string MaTieuChi { get; set; } = string.Empty;

    public decimal Diem { get; set; }
}

/// <summary>Chấm điểm lần đầu cho một phiên thực tập.</summary>
public class ChamDiemRequest
{
    [Required(ErrorMessage = "Phiên thực tập không được để trống.")]
    public string MaPhien { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bộ rubric không được để trống.")]
    public string MaBoRubric { get; set; } = string.Empty;

    public List<DiemTieuChiRequest> DiemChiTiet { get; set; } = new();

    [MaxLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string? NhanXet { get; set; }
}

/// <summary>Sửa điểm đã chấm (chưa được xác nhận).</summary>
public class SuaDiemRequest
{
    [Required(ErrorMessage = "Bộ rubric không được để trống.")]
    public string MaBoRubric { get; set; } = string.Empty;

    public List<DiemTieuChiRequest> DiemChiTiet { get; set; } = new();

    [MaxLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string? NhanXet { get; set; }
}

/// <summary>Giáo vụ/Admin xác nhận (hoặc bỏ xác nhận) phiếu doanh nghiệp đã chấm.</summary>
public class XacNhanDanhGiaRequest
{
    public bool XacNhan { get; set; } = true;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class DiemTieuChiResponse
{
    public string MaTieuChi { get; set; } = string.Empty;
    public string TenTieuChi { get; set; } = string.Empty;
    public int TrongSo { get; set; }
    public decimal Diem { get; set; }
}

/// <summary>Phiếu doanh nghiệp chấm quá trình thực tập (P4.2).</summary>
public class DanhGiaThucTapResponse
{
    public string MaDanhGia { get; set; } = string.Empty;
    public string MaPhien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? TenDoanhNghiep { get; set; }
    public string MaBoRubric { get; set; } = string.Empty;
    public string? TenBoRubric { get; set; }
    public string MaNhanVienCham { get; set; } = string.Empty;
    public string? TenNhanVienCham { get; set; }
    public List<DiemTieuChiResponse> DiemChiTiet { get; set; } = new();
    public decimal DiemTong { get; set; }
    public string? NhanXet { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime? NgayCham { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgaySua { get; set; }
}

/// <summary>Phiếu giảng viên chấm sản phẩm/báo cáo (P4.3).</summary>
public class DanhGiaSanPhamResponse
{
    public string MaDanhGia { get; set; } = string.Empty;
    public string MaPhien { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? TenDoanhNghiep { get; set; }
    public string MaBoRubric { get; set; } = string.Empty;
    public string? TenBoRubric { get; set; }
    public string MaGiangVienCham { get; set; } = string.Empty;
    public string? TenGiangVienCham { get; set; }
    public List<DiemTieuChiResponse> DiemChiTiet { get; set; } = new();
    public decimal DiemTong { get; set; }
    public string? NhanXet { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime? NgayCham { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgaySua { get; set; }
}
