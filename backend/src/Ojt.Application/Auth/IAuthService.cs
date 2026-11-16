using Ojt.Application.Auth.Dtos;

namespace Ojt.Application.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress);
    Task<ChangePasswordResponse> ChangePasswordAsync(string maNguoiDung, ChangePasswordRequest request);
    Task<bool> ValidateRefreshTokenAsync(string refreshToken);
    Task LogoutAsync(string maNguoiDung);
}
