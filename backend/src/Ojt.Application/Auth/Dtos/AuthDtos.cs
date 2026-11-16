namespace Ojt.Application.Auth.Dtos;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string MaNguoiDung { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaGiangVien { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
}

public class ChangePasswordRequest
{
    public string MatKhauCu { get; set; } = string.Empty;
    public string MatKhauMoi { get; set; } = string.Empty;
}

public class ChangePasswordResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
