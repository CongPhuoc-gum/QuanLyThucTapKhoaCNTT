using System.Security.Claims;
using Ojt.Domain.Entities;

namespace Ojt.Application.Auth;

public record TokenResult(string Token, DateTime HetHan);

public interface ITokenService
{
    TokenResult TaoAccessToken(NguoiDung nguoiDung, string? maSinhVien, string? maGiangVien, string? maDoanhNghiep);

    TokenResult TaoRefreshToken(NguoiDung nguoiDung);

    /// <summary>Đọc + xác thực refresh token; trả null nếu không hợp lệ/hết hạn/sai loại token.</summary>
    ClaimsPrincipal? DocRefreshToken(string token);
}
