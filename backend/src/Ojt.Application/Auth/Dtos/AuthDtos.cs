using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Auth.Dtos;

public class LoginRequest
{
    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    public string MatKhau { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime AccessTokenHetHan { get; set; }
    public string MaNguoiDung { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;

    /// <summary>Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy; null nếu không có.</summary>
    public string? VaiTroPhu { get; set; }

    public string? MaSinhVien { get; set; }
    public string? MaGiangVien { get; set; }
    public string? MaDoanhNghiep { get; set; }
    public string? MaNhanVien { get; set; }

    /// <summary>Vai trò nội bộ DN: HR / Mentor / CaHai (null với vai trò khác).</summary>
    public string? VaiTroNoiBo { get; set; }
    public bool PhaiDoiMatKhau { get; set; }

    /// <summary>Ngày cuối phải đổi mật khẩu lần đầu; null nếu không áp dụng.</summary>
    public DateOnly? HanDoiMatKhau { get; set; }

    /// <summary>Số ngày còn lại để đổi mật khẩu (âm = đã quá hạn); null nếu không áp dụng.</summary>
    public int? SoNgayConLaiDoiMatKhau { get; set; }

    /// <summary>Đã quá hạn đổi mật khẩu lần đầu (chỉ cảnh báo, không khóa tài khoản).</summary>
    public bool QuaHanDoiMatKhau { get; set; }

    /// <summary>Sắp tới hạn đổi mật khẩu lần đầu.</summary>
    public bool SapHetHanDoiMatKhau { get; set; }

    /// <summary>Câu cảnh báo cho người dùng; null nếu chưa cần nhắc.</summary>
    public string? CanhBao { get; set; }
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mật khẩu cũ không được để trống.")]
    public string MatKhauCu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới không được để trống.")]
    [MinLength(8, ErrorMessage = "Mật khẩu mới phải có ít nhất 8 ký tự.")]
    [MaxLength(72, ErrorMessage = "Mật khẩu mới tối đa 72 ký tự.")]
    public string MatKhauMoi { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required(ErrorMessage = "Refresh token không được để trống.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class ThongTinNguoiDungResponse
{
    public string MaNguoiDung { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;

    /// <summary>Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy; null nếu không có.</summary>
    public string? VaiTroPhu { get; set; }

    public string TrangThai { get; set; } = string.Empty;
    public bool PhaiDoiMatKhau { get; set; }
    public string? SoDienThoai { get; set; }
    public string? AnhDaiDien { get; set; }
    public string? MaSinhVien { get; set; }
    public string? MaGiangVien { get; set; }
    public string? MaDoanhNghiep { get; set; }

    /// <summary>Khoá chính bảng nhan_vien_dn (dùng khi gán mentor).</summary>
    public string? MaNhanVien { get; set; }

    /// <summary>Vai trò nội bộ DN: HR / Mentor / CaHai (null với vai trò khác).</summary>
    public string? VaiTroNoiBo { get; set; }

    /// <summary>Ngày cuối phải đổi mật khẩu lần đầu; null nếu không áp dụng.</summary>
    public DateOnly? HanDoiMatKhau { get; set; }

    /// <summary>Số ngày còn lại để đổi mật khẩu (âm = đã quá hạn); null nếu không áp dụng.</summary>
    public int? SoNgayConLaiDoiMatKhau { get; set; }

    /// <summary>Đã quá hạn đổi mật khẩu lần đầu (chỉ cảnh báo, không khóa tài khoản).</summary>
    public bool QuaHanDoiMatKhau { get; set; }

    /// <summary>Sắp tới hạn đổi mật khẩu lần đầu.</summary>
    public bool SapHetHanDoiMatKhau { get; set; }

    /// <summary>Câu cảnh báo cho người dùng; null nếu chưa cần nhắc.</summary>
    public string? CanhBao { get; set; }
}
