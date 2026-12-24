using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Users.Dtos;

/// <summary>Bộ lọc danh sách người dùng.</summary>
public class NguoiDungQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? VaiTro { get; set; }
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public bool? PhaiDoiMatKhau { get; set; }
}

/// <summary>Hồ sơ kế thừa theo vai trò (chỉ khai báo field dùng chung, field không hợp lệ sẽ bị bỏ qua).</summary>
public class HoSoRequest
{
    // SinhVien
    public string? MaSoSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }
    public string? HeDaoTao { get; set; }
    public decimal? DiemTichLuy { get; set; }

    // GiangVien
    public string? MaSoGiangVien { get; set; }
    public string? HocVi { get; set; }
    public string? BoMon { get; set; }
    public string? ChuyenMon { get; set; }
    public int? SoSinhVienToiDa { get; set; }

    // GiaoVu
    public string? MaSoCanBo { get; set; }
    public string? BoPhan { get; set; }
    public string? ChucVu { get; set; }

    // NhanVienDN
    public string? MaDoanhNghiep { get; set; }
    public string? ChucDanh { get; set; }
    public int? SoSinhVienHuongDanToiDa { get; set; }

    /// <summary>Vai trò nội bộ trong doanh nghiệp: HR / Mentor / CaHai (bỏ trống = CaHai).</summary>
    public string? VaiTroNoiBo { get; set; }
}

public class TaoNguoiDungRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    public string VaiTro { get; set; } = string.Empty;

    /// <summary>
    /// Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy. Hiện chỉ nhận vai trò
    /// lãnh đạo (LanhDaoKhoa, TrungKhoa, TrungBoMon) và phải khác vai trò chính.
    /// </summary>
    public string? VaiTroPhu { get; set; }

    public string? SoDienThoai { get; set; }
    public string? GioiTinh { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? Cccd { get; set; }
    public string? DiaChiThuongTru { get; set; }

    /// <summary>Mật khẩu ban đầu; bỏ trống sẽ dùng mật khẩu mặc định trong cấu hình.</summary>
    public string? MatKhau { get; set; }

    public HoSoRequest? HoSo { get; set; }
}

public class SuaNguoiDungRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    /// <summary>Vai trò chính mới; null/trống = giữ nguyên. Chỉ Admin được đổi (service kiểm tra) và không tự đổi của mình.</summary>
    public string? VaiTro { get; set; }

    /// <summary>Vai trò phụ (kiêm nhiệm); null = giữ nguyên, chuỗi rỗng = bỏ hết.</summary>
    public string? VaiTroPhu { get; set; }

    public string? SoDienThoai { get; set; }
    public string? GioiTinh { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? DiaChiThuongTru { get; set; }
    public string? AnhDaiDien { get; set; }
    public HoSoRequest? HoSo { get; set; }
}

public class KhoaTaiKhoanRequest
{
    [Required(ErrorMessage = "Lý do khóa không được để trống.")]
    [MaxLength(300, ErrorMessage = "Lý do khóa tối đa 300 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}

public class NguoiDungResponse
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string? VaiTroPhu { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public bool PhaiDoiMatKhau { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Cccd { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public DateOnly? NgayCapTaiKhoan { get; set; }
    public DateTime NgayTao { get; set; }
    public HoSoResponse? HoSo { get; set; }
}

public class HoSoResponse
{
    /// <summary>Khoá chính bảng sinh_vien (dùng khi tạo phiên thực tập, hồ sơ ngoại ngữ…).</summary>
    public string? MaSinhVien { get; set; }

    /// <summary>Khoá chính bảng giang_vien (dùng khi gán giảng viên hướng dẫn).</summary>
    public string? MaGiangVien { get; set; }

    /// <summary>Khoá chính bảng nhan_vien_dn (dùng khi gán mentor cho phiên thực tập).</summary>
    public string? MaNhanVien { get; set; }

    /// <summary>Khoá chính bảng giao_vu.</summary>
    public string? MaGiaoVu { get; set; }

    public string? MaSoSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }
    public string? HeDaoTao { get; set; }
    public decimal? DiemTichLuy { get; set; }
    public string? MaSoGiangVien { get; set; }
    public string? HocVi { get; set; }
    public string? BoMon { get; set; }
    public string? ChuyenMon { get; set; }
    public int? SoSinhVienToiDa { get; set; }
    public string? MaSoCanBo { get; set; }
    public string? BoPhan { get; set; }
    public string? ChucVu { get; set; }
    public string? MaDoanhNghiep { get; set; }
    public string? TenDoanhNghiep { get; set; }
    public string? ChucDanh { get; set; }
    public int? SoSinhVienHuongDanToiDa { get; set; }
    public string? VaiTroNoiBo { get; set; }
}

public class TaoNguoiDungResponse
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string? VaiTroPhu { get; set; }
    public bool PhaiDoiMatKhau { get; set; }

    /// <summary>Mật khẩu ban đầu (chỉ trả về 1 lần khi cấp tài khoản để giáo vụ gửi cho người dùng).</summary>
    public string? MatKhauBanDau { get; set; }
}

public class ImportNguoiDungRequest
{
    /// <summary>Tên file Excel/CSV nguồn (để tra cứu lịch sử import).</summary>
    [MaxLength(255, ErrorMessage = "Tên file tối đa 255 ký tự.")]
    public string? TenFile { get; set; }

    [Required(ErrorMessage = "Danh sách người dùng không được để trống.")]
    [MinLength(1, ErrorMessage = "Cần ít nhất 1 dòng dữ liệu.")]
    public List<TaoNguoiDungRequest> DanhSach { get; set; } = new();

    /// <summary>
    /// Bỏ qua dòng có email đã tồn tại thay vì báo lỗi. Dùng khi import lại file đã
    /// từng import một phần: tài khoản gốc được giữ nguyên, chỉ tạo tài khoản mới.
    /// </summary>
    public bool BoQuaDaTonTai { get; set; }
}

public class ImportNguoiDungResponse
{
    public string MaLanImport { get; set; } = string.Empty;
    public int TongSoDong { get; set; }
    public int ThanhCong { get; set; }
    public int ThatBai { get; set; }

    /// <summary>Số dòng bị bỏ qua vì email đã tồn tại (khi bật <see cref="ImportNguoiDungRequest.BoQuaDaTonTai"/>).</summary>
    public int BoQua { get; set; }

    public List<string> Loi { get; set; } = new();

    /// <summary>Chi tiết các dòng được giữ nguyên vì tài khoản đã tồn tại.</summary>
    public List<string> DaBoQua { get; set; } = new();
}
