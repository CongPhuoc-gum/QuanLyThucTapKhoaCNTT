using Ojt.Application.Auth.Dtos;

namespace Ojt.Application.Auth;

public interface IAuthService
{
    /// <summary>Đăng nhập bằng email + mật khẩu, trả JWT access + refresh.</summary>
    Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress, CancellationToken cancellationToken = default);

    /// <summary>Đổi mật khẩu (bắt buộc ở lần đăng nhập đầu tiên).</summary>
    Task DoiMatKhauAsync(string maNguoiDung, ChangePasswordRequest request, CancellationToken cancellationToken = default);

    /// <summary>Cấp lại access token từ refresh token còn hạn.</summary>
    Task<LoginResponse> RefreshAsync(string refreshToken, string ipAddress, CancellationToken cancellationToken = default);

    /// <summary>Đăng xuất (thu hồi refresh token).</summary>
    Task DangXuatAsync(string maNguoiDung, CancellationToken cancellationToken = default);

    /// <summary>Thông tin người dùng hiện tại.</summary>
    Task<ThongTinNguoiDungResponse> LayThongTinAsync(string maNguoiDung, CancellationToken cancellationToken = default);
}
