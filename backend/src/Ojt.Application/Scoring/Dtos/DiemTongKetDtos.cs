using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Scoring.Dtos;

/// <summary>Bộ lọc bảng điểm tổng kết.</summary>
public class DiemTongKetQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? MaSinhVien { get; set; }
    public string? XepLoai { get; set; }
    public string? TrangThaiKhoa { get; set; }
}

/// <summary>Giảng viên chốt điểm tổng kết cho một phiên thực tập.</summary>
public class ChotDiemRequest
{
    [Required(ErrorMessage = "Phiên thực tập không được để trống.")]
    public string MaPhien { get; set; } = string.Empty;
}

/// <summary>Giảng viên ghi đè điểm tổng kết (bắt buộc lý do khi có điều chỉnh).</summary>
public class DieuChinhDiemRequest
{
    /// <summary>Điểm điều chỉnh 0–100; null = bỏ điều chỉnh, quay về điểm tự động.</summary>
    public decimal? DiemTongDieuChinh { get; set; }

    [MaxLength(500, ErrorMessage = "Lý do sửa điểm tối đa 500 ký tự.")]
    public string? LyDoSuaDiem { get; set; }
}

/// <summary>Nhập điểm một thành phần tùy chỉnh (0–100) lên bản ghi điểm tổng kết.</summary>
public class NhapThanhPhanRequest
{
    public decimal Diem { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Một thành phần điểm hiển thị kèm bản ghi điểm tổng kết (gồm điểm lõi suy từ phiếu).</summary>
public class DiemThanhPhanItemResponse
{
    public string MaThanhPhan { get; set; } = string.Empty;
    public string TenThanhPhan { get; set; } = string.Empty;
    public string LoaiNguoiCham { get; set; } = string.Empty;
    public int TrongSo { get; set; }
    public decimal? Diem { get; set; }
}

/// <summary>Khóa / mở khóa (công bố) bảng điểm.</summary>
public class KhoaDiemRequest
{
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class DiemTongKetResponse
{
    public string MaDiem { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? NganhHoc { get; set; }

    // Thông tin phiên/giảng viên/doanh nghiệp để hiển thị & xuất CSV
    public string? MaPhien { get; set; }
    public string? MaGiangVien { get; set; }
    public string? TenGiangVien { get; set; }
    public string? TenDoanhNghiep { get; set; }

    public decimal? DiemThucTap { get; set; }
    public decimal? DiemSanPham { get; set; }
    public short TrongSoDoanhNghiep { get; set; }
    public short TrongSoGiangVien { get; set; }

    /// <summary>Điểm tổng tính tự động từ trọng số (null khi chưa đủ 2 đầu điểm).</summary>
    public decimal? DiemTongTuDong { get; set; }

    /// <summary>Điểm giảng viên ghi đè (null nếu không điều chỉnh).</summary>
    public decimal? DiemTongDieuChinh { get; set; }

    /// <summary>Điểm dùng để xếp loại/công bố: điều chỉnh nếu có, ngược lại tự động.</summary>
    public decimal? DiemCuoiCung { get; set; }

    public string? XepLoai { get; set; }
    public string TrangThaiKhoa { get; set; } = string.Empty;
    public string? NguoiKhoa { get; set; }
    public string? TenNguoiKhoa { get; set; }
    public DateTime? NgayKhoa { get; set; }
    public string? LyDoSuaDiem { get; set; }
    public DateTime NgayTao { get; set; }
    public DateTime? NgaySua { get; set; }

    /// <summary>Chi tiết điểm từng thành phần theo trọng số động của đợt (điểm lõi lấy từ phiếu chấm).</summary>
    public List<DiemThanhPhanItemResponse> DiemThanhPhan { get; set; } = new();
}

/// <summary>Yêu cầu xem dashboard điểm của một đợt.</summary>
public class DashboardDiemQuery
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;
}

public class DashboardXepLoaiItem
{
    public string XepLoai { get; set; } = string.Empty;
    public int SoLuong { get; set; }
}

public class DashboardDoanhNghiepItem
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? TenDoanhNghiep { get; set; }
    public int SoSinhVien { get; set; }
    public int SoDaChot { get; set; }
    public decimal? DiemTrungBinh { get; set; }
}

public class DashboardDiemResponse
{
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }

    /// <summary>Tổng số phiên thực tập (không tính rút/ngừng).</summary>
    public int TongSinhVien { get; set; }

    public int DaChot { get; set; }
    public int ChuaChot { get; set; }
    public int DaKhoa { get; set; }
    public int ChuaKhoa { get; set; }

    /// <summary>Điểm trung bình của các bản ghi đã đủ điểm.</summary>
    public decimal? DiemTrungBinh { get; set; }

    public int SoDat { get; set; }

    /// <summary>Tỉ lệ đạt (%) trên số sinh viên đã chốt.</summary>
    public decimal? TyLeDat { get; set; }

    public List<DashboardXepLoaiItem> DanhSachXepLoai { get; set; } = new();
    public List<DashboardDoanhNghiepItem> DanhSachDoanhNghiep { get; set; } = new();
}

/// <summary>Kết quả xuất bảng điểm (CSV UTF-8 BOM để mở bằng Excel).</summary>
public sealed record XuatDiemResult(byte[] NoiDung, string TenFile, string ContentType);
