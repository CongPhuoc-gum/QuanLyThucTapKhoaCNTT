using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.DeXuatDoanhNghiep.Dtos;

/// <summary>Tạo đề xuất doanh nghiệp mới (GV/giáo vụ/Admin).</summary>
public class TaoDeXuatDoanhNghiepRequest
{
    [Required(ErrorMessage = "Tên doanh nghiệp không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên doanh nghiệp tối đa 150 ký tự.")]
    public string TenDoanhNghiep { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mã số thuế không được để trống.")]
    [MaxLength(20, ErrorMessage = "Mã số thuế tối đa 20 ký tự.")]
    public string MaSoThue { get; set; } = string.Empty;

    [MaxLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    public string? DiaChi { get; set; }

    [MaxLength(100, ErrorMessage = "Email liên hệ tối đa 100 ký tự.")]
    [EmailAddress(ErrorMessage = "Email liên hệ không hợp lệ.")]
    public string? EmailLienHe { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại liên hệ tối đa 15 ký tự.")]
    public string? DienThoaiLienHe { get; set; }

    [MaxLength(150, ErrorMessage = "Người liên hệ tối đa 150 ký tự.")]
    public string? NguoiLienHe { get; set; }

    [MaxLength(200, ErrorMessage = "Website tối đa 200 ký tự.")]
    public string? Website { get; set; }

    /// <summary>Thông tin HR/Mentor không bắt buộc khi đề xuất (cô góp ý 24/12/2026); cấp tài khoản sau khi có thông tin.</summary>
    [MaxLength(100, ErrorMessage = "Họ tên HR tối đa 100 ký tự.")]
    public string? HoTenHr { get; set; }

    [MaxLength(150, ErrorMessage = "Email HR tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email HR không hợp lệ.")]
    public string? EmailHr { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại HR tối đa 15 ký tự.")]
    public string? DienThoaiHr { get; set; }

    [MaxLength(100, ErrorMessage = "Họ tên mentor tối đa 100 ký tự.")]
    public string? HoTenMentor { get; set; }

    [MaxLength(150, ErrorMessage = "Email mentor tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email mentor không hợp lệ.")]
    public string? EmailMentor { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại mentor tối đa 15 ký tự.")]
    public string? DienThoaiMentor { get; set; }

    public int? SoSvDuKien { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Bộ lọc danh sách đề xuất doanh nghiệp.</summary>
public class DeXuatDoanhNghiepQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
}

public class DeXuatDoanhNghiepResponse
{
    public string MaDeXuat { get; set; } = string.Empty;
    public string MaNguoiDeXuat { get; set; } = string.Empty;
    public string? HoTenNguoiDeXuat { get; set; }
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string MaSoThue { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    public string? EmailLienHe { get; set; }
    public string? DienThoaiLienHe { get; set; }
    public string? NguoiLienHe { get; set; }
    public string? Website { get; set; }
    public string HoTenHr { get; set; } = string.Empty;
    public string EmailHr { get; set; } = string.Empty;
    public string? DienThoaiHr { get; set; }
    public string? HoTenMentor { get; set; }
    public string? EmailMentor { get; set; }
    public string? DienThoaiMentor { get; set; }
    public int? SoSvDuKien { get; set; }
    public string? GhiChu { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string? MaNguoiDuyet { get; set; }
    public string? HoTenNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? MaDoanhNghiep { get; set; }
    public string? TenDoanhNghiepDaTao { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>Yêu cầu từ chối đề xuất (bắt buộc lý do).</summary>
public class TuChoiDeXuatDoanhNghiepRequest
{
    [Required(ErrorMessage = "Lý do từ chối không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}

/// <summary>Kết quả tạo/gắn doanh nghiệp từ đề xuất đã duyệt.</summary>
public class TaoDoanhNghiepTuDeXuatResponse
{
    public string MaDeXuat { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;

    /// <summary>TRUE khi đã có doanh nghiệp cùng MST trong hệ thống nên dùng lại bản ghi cũ.</summary>
    public bool Reused { get; set; }
}

/// <summary>Một tài khoản nhân viên DN đã được cấp từ đề xuất.</summary>
public class TaiKhoanNhanVienDnDaCap
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTroNoiBo { get; set; } = string.Empty;
    public bool DaGuiMail { get; set; }
}

/// <summary>
/// Cập nhật thông tin HR/Mentor của đề xuất (nhập bổ sung sau khi đã tạo DN khi lúc đầu đề xuất chưa có).
/// Mọi trường không bắt buộc — để trống nghĩa là xoá giá trị cũ của trường đó.
/// </summary>
public class CapNhatThongTinHrMentorRequest
{
    [MaxLength(100, ErrorMessage = "Họ tên HR tối đa 100 ký tự.")]
    public string? HoTenHr { get; set; }

    [MaxLength(150, ErrorMessage = "Email HR tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email HR không hợp lệ.")]
    public string? EmailHr { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại HR tối đa 15 ký tự.")]
    public string? DienThoaiHr { get; set; }

    [MaxLength(100, ErrorMessage = "Họ tên mentor tối đa 100 ký tự.")]
    public string? HoTenMentor { get; set; }

    [MaxLength(150, ErrorMessage = "Email mentor tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email mentor không hợp lệ.")]
    public string? EmailMentor { get; set; }

    [MaxLength(15, ErrorMessage = "Số điện thoại mentor tối đa 15 ký tự.")]
    public string? DienThoaiMentor { get; set; }
}

/// <summary>Kết quả cấp tài khoản HR/Mentor từ đề xuất. Mật khẩu trả 1 lần để giáo vụ gửi lại bằng tay khi mail lỗi.</summary>
public class CapTaiKhoanDeXuatResponse
{
    public string MaDeXuat { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? MatKhauBanDau { get; set; }
    public string? CanhBao { get; set; }
    public List<TaiKhoanNhanVienDnDaCap> TaiKhoanDaTao { get; set; } = new();
}

/// <summary>Cấp tài khoản HR/Mentor hàng loạt cho các DN đã tick chọn (lấy từ đề xuất đã tạo DN).</summary>
public class CapTaiKhoanHangLoatRequest
{
    [Required(ErrorMessage = "Chọn ít nhất một doanh nghiệp.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một doanh nghiệp.")]
    public List<string> MaDoanhNghips { get; set; } = new();
}

public class KetQuaCapTaiKhoanHangLoatItem
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public bool ThanhCong { get; set; }
    /// <summary>DaCap / DaCoTaiKhoan / ChuaCoThongTin / KhongCoDeXuat / Loi.</summary>
    public string TrangThai { get; set; } = string.Empty;
    public string? Loi { get; set; }
    public string? CanhBao { get; set; }
    public string? MatKhauBanDau { get; set; }
    public List<TaiKhoanNhanVienDnDaCap> TaiKhoanDaTao { get; set; } = new();
}

public class CapTaiKhoanHangLoatResponse
{
    public int TongSo { get; set; }
    public int SoDaCap { get; set; }
    public int SoBoQua { get; set; }
    public int SoLoi { get; set; }
    public string? MatKhauBanDau { get; set; }
    public List<KetQuaCapTaiKhoanHangLoatItem> KetQua { get; set; } = new();
}

/// <summary>HR/CaHai của doanh nghiệp tự thêm nhân viên DN mới.</summary>
public class ThemNhanVienDnRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email không được để trống.")]
    [MaxLength(150, ErrorMessage = "Email tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(15, ErrorMessage = "Số điện thoại tối đa 15 ký tự.")]
    public string? DienThoai { get; set; }

    [MaxLength(20, ErrorMessage = "Vai trò nội bộ tối đa 20 ký tự.")]
    public string? VaiTroNoiBo { get; set; }
}

/// <summary>Kết quả HR tự thêm nhân viên DN (mật khẩu trả 1 lần như cấp tài khoản).</summary>
public class ThemNhanVienDnResponse
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string MaNhanVien { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTroNoiBo { get; set; } = string.Empty;
    public string? MatKhauBanDau { get; set; }
    public bool DaGuiMail { get; set; }
}
