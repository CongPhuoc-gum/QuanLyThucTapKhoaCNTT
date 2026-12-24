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

/// <summary>
/// Một dòng trong file quyết định phân công thực tập (mẫu QĐ HKDN):
/// họ tên, MSSV, đơn vị thực tập, địa chỉ, thời gian thực tập và giảng viên hướng dẫn.
/// </summary>
public class DongImportPhienOjt
{
    /// <summary>Số dòng thật trong file Excel — dùng để báo lỗi đúng vị trí.</summary>
    public int Dong { get; set; }

    /// <summary>Tên sheet chứa dòng — file có nhiều sheet thì báo lỗi mới phân biệt được.</summary>
    [MaxLength(100, ErrorMessage = "Tên sheet tối đa 100 ký tự.")]
    public string? Sheet { get; set; }

    [MaxLength(100, ErrorMessage = "Họ tên sinh viên tối đa 100 ký tự.")]
    public string HoTenSinhVien { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Mã số sinh viên tối đa 15 ký tự.")]
    public string MaSoSinhVien { get; set; } = string.Empty;

    [MaxLength(150, ErrorMessage = "Tên đơn vị thực tập tối đa 150 ký tự.")]
    public string TenDonVi { get; set; } = string.Empty;

    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string? DiaChi { get; set; }

    /// <summary>Khoảng thời gian thực tập, ví dụ 13/10/2025-12/01/2026. Bỏ trống = lấy theo đợt.</summary>
    [MaxLength(50, ErrorMessage = "Thời gian thực tập tối đa 50 ký tự.")]
    public string? ThoiGianThucTap { get; set; }

    /// <summary>Mã GV, email GV hoặc họ tên GV. Bỏ trống = dùng giảng viên mặc định của lần import.</summary>
    [MaxLength(100, ErrorMessage = "Giảng viên hướng dẫn tối đa 100 ký tự.")]
    public string? GiangVienHuongDan { get; set; }

    /// <summary>Tên mentor hướng dẫn tại doanh nghiệp (sinh viên tự điền trong file phân công).</summary>
    [MaxLength(100, ErrorMessage = "Tên mentor tối đa 100 ký tự.")]
    public string? TenNhanVienHuongDan { get; set; }

    /// <summary>Email mentor — dùng để khớp mentor đã có trong doanh nghiệp trước khi tạo mới.</summary>
    [MaxLength(150, ErrorMessage = "Email mentor tối đa 150 ký tự.")]
    public string? EmailNhanVienHuongDan { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại mentor tối đa 15 ký tự.")]
    public string? SoDienThoaiNhanVienHuongDan { get; set; }
}

/// <summary>Import danh sách phân công thực tập từ Excel (theo mẫu QĐ HKDN).</summary>
public class ImportPhienOjtRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    /// <summary>GVHD dùng cho các dòng bỏ trống cột giảng viên.</summary>
    public string? MaGiangVienMacDinh { get; set; }

    /// <summary>Doanh nghiệp dùng cho các dòng bỏ trống cột đơn vị thực tập.</summary>
    public string? MaDoanhNghiepMacDinh { get; set; }

    /// <summary>Tự tạo tài khoản + hồ sơ sinh viên khi MSSV chưa có trong hệ thống.</summary>
    public bool TaoTaiKhoanThieu { get; set; } = true;

    /// <summary>Tự tạo doanh nghiệp với MST tạm khi tên đơn vị chưa có trong hệ thống.</summary>
    public bool TaoDoanhNghiepThieu { get; set; } = true;

    /// <summary>Tự tạo hồ sơ mentor (không cấp mật khẩu đăng nhập) khi chưa có trong doanh nghiệp.</summary>
    public bool TaoNhanVienHuongDanThieu { get; set; } = true;

    /// <summary>
    /// Chỉ nhận sinh viên có trong danh sách đăng ký học phần của đợt. Dùng cho file
    /// phân công xuất từ danh sách đăng ký để tránh nhập nhầm sinh viên ngoài đợt.
    /// </summary>
    public bool ChiNhanSinhVienDaDangKy { get; set; }

    [MaxLength(255, ErrorMessage = "Tên file tối đa 255 ký tự.")]
    public string? TenFile { get; set; }

    [Required(ErrorMessage = "Danh sách phân công không được để trống.")]
    [MinLength(1, ErrorMessage = "Cần ít nhất 1 dòng dữ liệu.")]
    [MaxLength(500, ErrorMessage = "Mỗi lần chỉ import tối đa 500 dòng.")]
    public List<DongImportPhienOjt> DanhSach { get; set; } = new();
}

/// <summary>Kết quả import phiên thực tập: báo theo từng dòng, dòng lỗi không chặn dòng khác.</summary>
public class ImportPhienOjtResponse
{
    public string MaLanImport { get; set; } = string.Empty;
    public int TongSoDong { get; set; }
    public int ThanhCong { get; set; }
    public int ThatBai { get; set; }
    public int BoQua { get; set; }

    /// <summary>Số tài khoản sinh viên được tạo mới trong lần import.</summary>
    public int TaiKhoanMoi { get; set; }

    /// <summary>Số doanh nghiệp được tạo mới với MST tạm trong lần import.</summary>
    public int DoanhNghiepMoi { get; set; }

    /// <summary>Số hồ sơ mentor được tạo mới trong lần import (không cấp mật khẩu đăng nhập).</summary>
    public int NhanVienMoi { get; set; }

    public List<string> Loi { get; set; } = new();

    /// <summary>Chi tiết các dòng bỏ qua (sinh viên đã có phiên trong đợt).</summary>
    public List<string> DaBoQua { get; set; } = new();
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

    /// <summary>TRUE = phiên chính tính điểm; FALSE = phiên phụ (nhãn "Phụ — không tính điểm").</summary>
    public bool LaPhienChinh { get; set; } = true;

    public string? LyDoNghi { get; set; }
    public DateOnly? NgayNghi { get; set; }
    public string? GhiChu { get; set; }

    public int SoNhatKy { get; set; }
    public int SoBaiNop { get; set; }

    /// <summary>Số nhật ký đã được mentor/GV duyệt (tiến độ thực tập).</summary>
    public int SoNhatKyDaDuyet { get; set; }

    /// <summary>Số nhật ký đang chờ duyệt.</summary>
    public int SoNhatKyChoDuyet { get; set; }

    public DateTime NgayTao { get; set; }
}
