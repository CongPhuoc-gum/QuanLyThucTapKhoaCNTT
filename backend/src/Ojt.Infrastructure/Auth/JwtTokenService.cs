using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Ojt.Application.Auth;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Auth;

/// <summary>Tạo/đọc JWT access token (30 phút) và refresh token (7 ngày).</summary>
public class JwtTokenService : ITokenService
{
    public const string ClaimVaiTroChinh = "vaiTroChinh";
    public const string ClaimMaSinhVien = "maSinhVien";
    public const string ClaimMaGiangVien = "maGiangVien";
    public const string ClaimMaDoanhNghiep = "maDoanhNghiep";
    public const string ClaimPhaiDoiMatKhau = "mustChangePassword";
    public const string ClaimLoaiToken = "token_type";
    public const string LoaiAccess = "access";
    public const string LoaiRefresh = "refresh";

    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public TokenResult TaoAccessToken(NguoiDung nguoiDung, string? maSinhVien, string? maGiangVien, string? maDoanhNghiep)
    {
        var phut = double.TryParse(_configuration["Jwt:AccessMinutes"], out var m) ? m : 30;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, nguoiDung.Id),
            new(JwtRegisteredClaimNames.Email, nguoiDung.Email),
            new(ClaimTypes.NameIdentifier, nguoiDung.Id),
            new(ClaimTypes.Name, nguoiDung.HoTen),
            new(ClaimVaiTroChinh, nguoiDung.VaiTro),
            new(ClaimTypes.Role, nguoiDung.VaiTro),
            new(ClaimMaSinhVien, maSinhVien ?? string.Empty),
            new(ClaimMaGiangVien, maGiangVien ?? string.Empty),
            new(ClaimMaDoanhNghiep, maDoanhNghiep ?? string.Empty),
            new(ClaimPhaiDoiMatKhau, nguoiDung.PhaiDoiMatKhau ? "true" : "false"),
            new(ClaimLoaiToken, LoaiAccess),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Vai trò phụ (kiêm nhiệm) được phát thêm claim role để [Authorize(Roles=...)]
        // và ICurrentUser.IsInRole nhận đúng; vai trò chính vẫn giữ nguyên thứ tự đầu.
        foreach (var vaiTroPhu in VaiTro.TachVaiTroPhu(nguoiDung.VaiTroPhu))
        {
            if (!string.Equals(vaiTroPhu, nguoiDung.VaiTro, StringComparison.Ordinal))
                claims.Add(new Claim(ClaimTypes.Role, vaiTroPhu));
        }

        return TaoToken(claims, DateTime.UtcNow.AddMinutes(phut));
    }

    public TokenResult TaoRefreshToken(NguoiDung nguoiDung)
    {
        var ngay = double.TryParse(_configuration["Jwt:RefreshDays"], out var d) ? d : 7;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, nguoiDung.Id),
            new(ClaimLoaiToken, LoaiRefresh),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return TaoToken(claims, DateTime.UtcNow.AddDays(ngay));
    }

    public ClaimsPrincipal? DocRefreshToken(string token)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(token, ThamSoXacThuc(), out _);

            var loai = principal.FindFirst(ClaimLoaiToken)?.Value;
            return loai == LoaiRefresh ? principal : null;
        }
        catch
        {
            return null;
        }
    }

    private TokenResult TaoToken(IEnumerable<Claim> claims, DateTime hetHan)
    {
        var handler = new JwtSecurityTokenHandler();
        var jwt = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: hetHan,
            signingCredentials: new SigningCredentials(KhoaKy(), SecurityAlgorithms.HmacSha256));

        return new TokenResult(handler.WriteToken(jwt), hetHan);
    }

    private TokenValidationParameters ThamSoXacThuc() => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = _configuration["Jwt:Issuer"],
        ValidAudience = _configuration["Jwt:Audience"],
        IssuerSigningKey = KhoaKy(),
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    private SymmetricSecurityKey KhoaKy()
    {
        var key = _configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < 32)
            throw new InvalidOperationException("Jwt:Key phải có ít nhất 32 ký tự.");

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }
}
