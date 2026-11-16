using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Ojt.Application.Auth;
using Ojt.Application.Auth.Dtos;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;

namespace Ojt.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;

    public AuthService(AppDbContext dbContext, IConfiguration configuration)
    {
        _dbContext = dbContext;
        _configuration = configuration;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress)
    {
        var nguoiDung = await _dbContext.NguoiDungs
            .FirstOrDefaultAsync(n => n.Email == request.Email && !n.DaXoa);

        if (nguoiDung == null)
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không đúng.");

        if (nguoiDung.TrangThai == "TamKhoa")
            throw new UnauthorizedAccessException("Tài khoản đã bị tạm khóa. Vui lòng liên hệ giáo vụ.");

        if (nguoiDung.TrangThai == "DaKhoa")
            throw new UnauthorizedAccessException("Tài khoản đã bị khóa. Vui lòng liên hệ giáo vụ.");

        // Verify password
        if (!BCrypt.Net.BCrypt.Verify(request.MatKhau, nguoiDung.MatKhauHash))
        {
            // TODO: Implement failed attempt counter in Redis
            throw new UnauthorizedAccessException("Email hoặc mật khẩu không đúng.");
        }

        // Get related info
        string maSinhVien = string.Empty;
        string maGiangVien = string.Empty;
        string maDoanhNghiep = string.Empty;

        var sv = await _dbContext.SinhViens.FirstOrDefaultAsync(s => s.MaNguoiDung == nguoiDung.Id && !s.DaXoa);
        if (sv != null) maSinhVien = sv.Id;

        var gv = await _dbContext.GiangViens.FirstOrDefaultAsync(g => g.MaNguoiDung == nguoiDung.Id && !g.DaXoa);
        if (gv != null) maGiangVien = gv.Id;

        var nv = await _dbContext.NhanVienDns
            .Include(n => n.DoanhNghiep)
            .FirstOrDefaultAsync(n => n.Id == nguoiDung.Id && !n.DaXoa);
        if (nv != null && nv.DoanhNghiep != null) maDoanhNghiep = nv.DoanhNghiep.Id;

        var accessToken = GenerateAccessToken(nguoiDung, maSinhVien, maGiangVien, maDoanhNghiep);
        var refreshToken = GenerateRefreshToken();

        // TODO: Save refresh token to DB/Redis

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            MaSinhVien = maSinhVien,
            MaGiangVien = maGiangVien,
            MaDoanhNghiep = maDoanhNghiep,
            MustChangePassword = nguoiDung.PhaiDoiMatKhau
        };
    }

    public async Task<ChangePasswordResponse> ChangePasswordAsync(string maNguoiDung, ChangePasswordRequest request)
    {
        var nguoiDung = await _dbContext.NguoiDungs.FindAsync(maNguoiDung);
        if (nguoiDung == null)
            return new ChangePasswordResponse { Success = false, Message = "Không tìm thấy người dùng." };

        // Verify old password
        if (!BCrypt.Net.BCrypt.Verify(request.MatKhauCu, nguoiDung.MatKhauHash))
            return new ChangePasswordResponse { Success = false, Message = "Mật khẩu cũ không đúng." };

        // Check new password is different from old
        if (BCrypt.Net.BCrypt.Verify(request.MatKhauMoi, nguoiDung.MatKhauHash))
            return new ChangePasswordResponse { Success = false, Message = "Mật khẩu mới phải khác mật khẩu cũ." };

        // Update password
        nguoiDung.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);
        nguoiDung.PhaiDoiMatKhau = false;
        nguoiDung.NgaySua = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        return new ChangePasswordResponse { Success = true, Message = "Đổi mật khẩu thành công." };
    }

    public Task<bool> ValidateRefreshTokenAsync(string refreshToken)
    {
        // TODO: Implement refresh token validation
        return Task.FromResult(false);
    }

    public Task LogoutAsync(string maNguoiDung)
    {
        // TODO: Revoke refresh token
        return Task.CompletedTask;
    }

    private string GenerateAccessToken(NguoiDung user, string maSinhVien, string maGiangVien, string maDoanhNghiep)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.VaiTro),
            new Claim("maSinhVien", maSinhVien),
            new Claim("maGiangVien", maGiangVien),
            new Claim("maDoanhNghiep", maDoanhNghiep),
            new Claim("mustChangePassword", user.PhaiDoiMatKhau.ToString().ToLower()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:AccessMinutes"] ?? "30")),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateRefreshToken()
    {
        return Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
    }
}
