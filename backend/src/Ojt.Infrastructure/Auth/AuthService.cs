using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Auth;
using Ojt.Application.Auth.Dtos;
using Ojt.Application.Common;
using Ojt.Application.Security;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private const int SoLanSaiKhoaTaiKhoan = 10;

    private readonly IAppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly ILoginAttemptTracker _attempts;
    private readonly IConfiguration _configuration;

    public AuthService(
        IAppDbContext db,
        ITokenService tokens,
        ILoginAttemptTracker attempts,
        IConfiguration configuration)
    {
        _db = db;
        _tokens = tokens;
        _attempts = attempts;
        _configuration = configuration;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, string ipAddress, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (_attempts.DangBiKhoa(email, out var conLai))
        {
            throw AppException.Locked(
                $"Tài khoản tạm khóa do sai mật khẩu nhiều lần. Vui lòng thử lại sau {Math.Ceiling(conLai.TotalMinutes)} phút.");
        }

        var nguoiDung = await _db.NguoiDungs
            .FirstOrDefaultAsync(n => n.Email == email, cancellationToken);

        if (nguoiDung is null)
        {
            _attempts.GhiNhanSai(email);
            throw AppException.Unauthorized();
        }

        if (nguoiDung.TrangThai == TrangThaiNguoiDung.TamKhoa)
            throw AppException.Locked("Tài khoản đã bị tạm khóa do sai mật khẩu quá số lần cho phép. Vui lòng liên hệ giáo vụ.");

        if (nguoiDung.TrangThai == TrangThaiNguoiDung.DaKhoa)
            throw AppException.Forbidden("Tài khoản đã bị khóa. Vui lòng liên hệ giáo vụ.");

        if (string.IsNullOrEmpty(nguoiDung.MatKhauHash) || !KiemTraMatKhau(request.MatKhau, nguoiDung.MatKhauHash))
        {
            var soLanSai = _attempts.GhiNhanSai(email);

            if (soLanSai >= SoLanSaiKhoaTaiKhoan)
            {
                nguoiDung.TrangThai = TrangThaiNguoiDung.TamKhoa;
                nguoiDung.NgayKhoa = DateTime.UtcNow;
                nguoiDung.LyDoKhoa = "Sai mật khẩu quá 10 lần";
                await _db.SaveChangesAsync(cancellationToken);

                throw AppException.Locked("Tài khoản đã bị tạm khóa do sai mật khẩu quá 10 lần. Vui lòng liên hệ giáo vụ.");
            }

            if (soLanSai >= 5)
                throw AppException.Locked("Sai mật khẩu 5 lần. Tài khoản tạm khóa 15 phút, vui lòng thử lại sau.");

            throw AppException.Unauthorized();
        }

        _attempts.Reset(email);

        return await TaoLoginResponseAsync(nguoiDung, cancellationToken);
    }

    public async Task DoiMatKhauAsync(string maNguoiDung, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        if (!KiemTraMatKhau(request.MatKhauCu, nguoiDung.MatKhauHash))
        {
            throw AppException.Unauthorized("Mật khẩu cũ không đúng.");
        }

        if (KiemTraMatKhau(request.MatKhauMoi, nguoiDung.MatKhauHash))
            throw new AppException("Mật khẩu mới phải khác mật khẩu cũ.", 422);

        nguoiDung.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(request.MatKhauMoi);
        nguoiDung.PhaiDoiMatKhau = false;
        nguoiDung.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<LoginResponse> RefreshAsync(string refreshToken, string ipAddress, CancellationToken cancellationToken = default)
    {
        var principal = _tokens.DocRefreshToken(refreshToken)
            ?? throw AppException.Unauthorized("Refresh token không hợp lệ hoặc đã hết hạn.");

        var maNguoiDung = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? principal.FindFirst("sub")?.Value;

        if (string.IsNullOrEmpty(maNguoiDung))
            throw AppException.Unauthorized("Refresh token không hợp lệ.");

        var nguoiDung = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.Unauthorized("Tài khoản không tồn tại.");

        if (nguoiDung.TrangThai != TrangThaiNguoiDung.HoatDong)
            throw AppException.Forbidden("Tài khoản không ở trạng thái hoạt động.");

        return await TaoLoginResponseAsync(nguoiDung, cancellationToken);
    }

    public Task DangXuatAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        // Refresh token là JWT stateless: muốn thu hồi tức thời cần blacklist bằng Redis.
        // TODO: thêm Redis blacklist theo jti khi hạ tầng có Redis.
        return Task.CompletedTask;
    }

    public async Task<ThongTinNguoiDungResponse> LayThongTinAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
            .Include(n => n.NhanVienDn)
            .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        return new ThongTinNguoiDungResponse
        {
            MaNguoiDung = nguoiDung.Id,
            HoTen = nguoiDung.HoTen,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            TrangThai = nguoiDung.TrangThai,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            SoDienThoai = nguoiDung.SoDienThoai,
            AnhDaiDien = nguoiDung.AnhDaiDien,
            MaSinhVien = nguoiDung.SinhVien?.Id,
            MaGiangVien = nguoiDung.GiangVien?.Id,
            MaDoanhNghiep = nguoiDung.NhanVienDn?.MaDoanhNghiep
        };
    }

    private async Task<LoginResponse> TaoLoginResponseAsync(NguoiDung nguoiDung, CancellationToken cancellationToken)    {
        // Lấy hồ sơ kế thừa để nhét vào JWT claim (DataScope dùng lại, không cần query lại)
        var maSinhVien = await _db.SinhViens
            .Where(s => s.MaNguoiDung == nguoiDung.Id)
            .Select(s => s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var maGiangVien = await _db.GiangViens
            .Where(g => g.MaNguoiDung == nguoiDung.Id)
            .Select(g => g.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var maDoanhNghiep = await _db.NhanVienDns
            .Where(n => n.MaNguoiDung == nguoiDung.Id)
            .Select(n => n.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

        var access = _tokens.TaoAccessToken(nguoiDung, maSinhVien, maGiangVien, maDoanhNghiep);
        var refresh = _tokens.TaoRefreshToken(nguoiDung);

        return new LoginResponse
        {
            AccessToken = access.Token,
            RefreshToken = refresh.Token,
            AccessTokenHetHan = access.HetHan,
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            HoTen = nguoiDung.HoTen,
            VaiTro = nguoiDung.VaiTro,
            MaSinhVien = maSinhVien,
            MaGiangVien = maGiangVien,
            MaDoanhNghiep = maDoanhNghiep,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau
        };
    }

    /// <summary>So khớp mật khẩu; hash hỏng/không đúng định dạng được coi là không khớp (không nổ 500).</summary>
    private static bool KiemTraMatKhau(string matKhau, string? hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(matKhau, hash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
