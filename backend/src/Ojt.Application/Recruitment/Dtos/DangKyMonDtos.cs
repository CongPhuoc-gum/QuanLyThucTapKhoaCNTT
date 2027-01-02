using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Học phần dùng cho ô chọn khi import đăng ký môn (HKDN / TTTN).</summary>
public class HocPhanResponse
{
    public string MaHocPhan { get; set; } = string.Empty;
    public string TenHocPhan { get; set; } = string.Empty;
    public string LoaiMon { get; set; } = string.Empty;
    public string? HocKy { get; set; }
    public string? NamHoc { get; set; }
    public string? MaQldt { get; set; }
    public string? MaCtdt { get; set; }
    public string? KhoaApDung { get; set; }
    public short? SoTinChi { get; set; }
    public string? MoTa { get; set; }

    /// <summary>Ngày hiệu lực lớp học phần trên QLDT (Phòng Đào tạo công bố).</summary>
    public DateOnly? NgayHieuLuc { get; set; }

    /// <summary>Số sinh viên đang đăng ký học phần này (không tính bản ghi đã xoá).</summary>
    public int SoSinhVienDangKy { get; set; }
}

/// <summary>Bộ lọc danh sách đăng ký môn của một đợt.</summary>
public class DangKyMonQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public string? MaHocPhan { get; set; }
    public string? LoaiMon { get; set; }
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
}

public class DangKyMonResponse
{
    public string MaDangKy { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }
    public string? HeDaoTao { get; set; }
    public string MaHocPhan { get; set; } = string.Empty;
    public string? MaQldt { get; set; }
    public string TenHocPhan { get; set; } = string.Empty;
    public string LoaiMon { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public DateTime NgayDangKy { get; set; }
}

/// <summary>Một dòng sinh viên đăng ký môn đọc từ file Excel.</summary>
public class DongImportDangKyMon
{
    /// <summary>Số dòng thật trong file Excel — dùng để báo lỗi đúng vị trí.</summary>
    public int Dong { get; set; }

    [MaxLength(100, ErrorMessage = "Tên sheet tối đa 100 ký tự.")]
    public string? Sheet { get; set; }

    [MaxLength(15, ErrorMessage = "Mã số sinh viên tối đa 15 ký tự.")]
    public string MaSoSinhVien { get; set; } = string.Empty;

    /// <summary>Mã môn (Mã QLDT) bắt buộc phải có trong file và khớp với học phần của đợt.</summary>
    [MaxLength(30, ErrorMessage = "Mã môn tối đa 30 ký tự.")]
    public string? MaMonQldt { get; set; }

    [MaxLength(100, ErrorMessage = "Họ tên sinh viên tối đa 100 ký tự.")]
    public string? HoTen { get; set; }

    [MaxLength(15, ErrorMessage = "Lớp tối đa 15 ký tự.")]
    public string? Lop { get; set; }

    [MaxLength(100, ErrorMessage = "Khoa tối đa 100 ký tự.")]
    public string? Khoa { get; set; }

    [MaxLength(100, ErrorMessage = "Ngành học tối đa 100 ký tự.")]
    public string? NganhHoc { get; set; }

    [MaxLength(15, ErrorMessage = "Hệ đào tạo tối đa 15 ký tự.")]
    public string? HeDaoTao { get; set; }
}

/// <summary>Import danh sách sinh viên đăng ký một học phần trong đợt.</summary>
public class ImportDangKyMonRequest
{
    [Required(ErrorMessage = "Học phần không được để trống.")]
    public string MaHocPhan { get; set; } = string.Empty;

    /// <summary>Tự tạo tài khoản sinh viên khi MSSV chưa có trong hệ thống.</summary>
    public bool TaoTaiKhoanThieu { get; set; } = true;

    [MaxLength(255, ErrorMessage = "Tên file tối đa 255 ký tự.")]
    public string? TenFile { get; set; }

    [Required(ErrorMessage = "Danh sách sinh viên không được để trống.")]
    [MinLength(1, ErrorMessage = "Cần ít nhất 1 dòng dữ liệu.")]
    [MaxLength(500, ErrorMessage = "Mỗi lần chỉ import tối đa 500 dòng.")]
    public List<DongImportDangKyMon> DanhSach { get; set; } = new();
}

/// <summary>Kết quả import đăng ký môn: báo theo từng dòng, dòng lỗi không chặn dòng khác.</summary>
public class ImportDangKyMonResponse
{
    public string MaLanImport { get; set; } = string.Empty;
    public string MaHocPhan { get; set; } = string.Empty;
    public string TenHocPhan { get; set; } = string.Empty;
    public string LoaiMon { get; set; } = string.Empty;
    public int TongSoDong { get; set; }
    public int ThanhCong { get; set; }
    public int ThatBai { get; set; }
    public int BoQua { get; set; }
    public int TaiKhoanMoi { get; set; }
    public List<string> Loi { get; set; } = new();
    public List<string> DaBoQua { get; set; } = new();
}

/// <summary>Một dòng danh mục lớp học phần xuất từ QLDT (để cập nhật ngày hiệu lực).</summary>
public class DongImportQldt
{
    /// <summary>Số dòng thật trong file Excel — dùng để báo lỗi đúng vị trí.</summary>
    public int Dong { get; set; }

    [MaxLength(20, ErrorMessage = "Mã QLDT tối đa 20 ký tự.")]
    public string MaQldt { get; set; } = string.Empty;

    [MaxLength(150, ErrorMessage = "Tên học phần tối đa 150 ký tự.")]
    public string? TenHocPhan { get; set; }

    public int? SoTinChi { get; set; }

    /// <summary>Ngày hiệu lực của lớp học phần trên QLDT (dd/MM/yyyy hoặc ngày Excel).</summary>
    public DateOnly? NgayHieuLuc { get; set; }

    [MaxLength(10, ErrorMessage = "Học kỳ tối đa 10 ký tự.")]
    public string? HocKy { get; set; }

    [MaxLength(10, ErrorMessage = "Năm học tối đa 10 ký tự.")]
    public string? NamHoc { get; set; }

    /// <summary>Chỉ dùng khi học phần chưa có trong danh mục: HocKyDoanhNghiep / ThucTapTotNghiep.</summary>
    [MaxLength(20, ErrorMessage = "Loại môn tối đa 20 ký tự.")]
    public string? LoaiMon { get; set; }
}

/// <summary>Import danh mục lớp học phần từ QLDT — cập nhật theo mã QLDT, không xóa học phần nào.</summary>
public class ImportQldtRequest
{
    [Required(ErrorMessage = "Danh sách học phần không được để trống.")]
    [MinLength(1, ErrorMessage = "Cần ít nhất 1 dòng dữ liệu.")]
    [MaxLength(500, ErrorMessage = "Mỗi lần chỉ import tối đa 500 dòng.")]
    public List<DongImportQldt> DanhSach { get; set; } = new();
}

/// <summary>Kết quả import danh mục QLDT: báo theo từng dòng, dòng lỗi không chặn dòng khác.</summary>
public class ImportQldtResponse
{
    public int TongSoDong { get; set; }
    public int DaCapNhat { get; set; }
    public int DaTaoMoi { get; set; }
    public int BoQua { get; set; }
    public int ThatBai { get; set; }
    public List<string> Loi { get; set; } = new();
    public List<string> DaBoQua { get; set; } = new();
}

/// <summary>Một dòng xem trước khi đồng bộ trực tiếp từ trang danh mục lớp học phần QLDT.</summary>
public class DongXemTruocQldt
{
    /// <summary>Mã QLDT trong danh mục hiện tại của hệ thống (bản chuẩn để áp dụng).</summary>
    public string MaQldt { get; set; } = string.Empty;

    /// <summary>Mã HP thô trên QLDT (có thể tiền tố KD…). </summary>
    public string MaQldtQLDT { get; set; } = string.Empty;

    public string? TenHocPhanQLDT { get; set; }
    public int? SoTinChiQLDT { get; set; }
    public DateOnly? NgayHieuLucQLDT { get; set; }

    public string? TenHocPhanHienTai { get; set; }
    public DateOnly? NgayHieuLucHienTai { get; set; }
    public short? SoTinChiHienTai { get; set; }

    /// <summary>QLDT khác dữ liệu hiện tại ở ngày hiệu lực/số tín chỉ/tên.</summary>
    public bool SeThayDoi { get; set; }

    /// <summary>Học phần chưa có trong danh mục — áp dụng sẽ tạo mới (cần chọn loại môn).</summary>
    public bool TaoMoi { get; set; }

    /// <summary>Chi tiết từng trường sẽ thay đổi (tên/ngày hiệu lực/số tín chỉ: cũ → mới).</summary>
    public List<string> CacThayDoi { get; set; } = new();
}

/// <summary>Kết quả xem trước đồng bộ QLDT (chưa ghi gì — áp dụng bằng endpoint ap-dung).</summary>
public class DongBoQldtPreviewResponse
{
    public int TongDongQLDT { get; set; }
    public int SoDongKhopDanhMuc { get; set; }
    public int SoDongTaoMoi { get; set; }
    public List<DongXemTruocQldt> DanhSach { get; set; } = new();
}

/// <summary>Đăng ký môn của chính sinh viên đang đăng nhập.</summary>
public class DangKyCuaToiResponse
{
    public string MaDangKy { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public string HocKy { get; set; } = string.Empty;
    public string NamHoc { get; set; } = string.Empty;
    public string MaHocPhan { get; set; } = string.Empty;
    public string? MaQldt { get; set; }
    public string TenHocPhan { get; set; } = string.Empty;
    public string LoaiMon { get; set; } = string.Empty;
    public short? SoTinChi { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public DateTime NgayDangKy { get; set; }
}
