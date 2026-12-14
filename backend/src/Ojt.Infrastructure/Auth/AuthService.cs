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
    private readonly TimeProvider _timeProvider;
    private readonly int _soNgayDoiMatKhauLanDau;
    private readonly int _soNgayCanhBaoTruocHan;

    /// <summary>
    /// Múi giờ dùng để xác định "hôm nay" của hạn đổi mật khẩu (ngày nghiệp vụ).
    /// Hỗ trợ cả ID IANA (Linux) và Windows, fallback UTC nếu không tìm thấy.
    /// </summary>
    private static readonly TimeZoneInfo MuiGioVietNam = TimMuiGioVietNam();

    public AuthService(
        IAppDbContext db,
        ITokenService tokens,
        ILoginAttemptTracker attempts,
        IConfiguration configuration,
        TimeProvider timeProvider)
    {
        _db = db;
        _tokens = tokens;
        _attempts = attempts;
        _configuration = configuration;
        _timeProvider = timeProvider;
        _soNgayDoiMatKhauLanDau = DocSoNguyen("Auth:SoNgayDoiMatKhauLanDau", HanDoiMatKhau.SoNgayMacDinh, 0, 365);
        _soNgayCanhBaoTruocHan = DocSoNguyen("Auth:SoNgayCanhBaoTruocHan", HanDoiMatKhau.SoNgayCanhBaoMacDinh, 0, 365);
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
        // Refresh token là JWT stateless: chưa thu hồi tức thời được (token sống tới hết hạn 30 phút
        // của access token/7 ngày của refresh token) — blacklist theo jti là pending, cân nhắc sau.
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

        var hanDoiMatKhau = TinhHanDoiMatKhau(nguoiDung);

        return new ThongTinNguoiDungResponse
        {
            MaNguoiDung = nguoiDung.Id,
            HoTen = nguoiDung.HoTen,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            VaiTroPhu = nguoiDung.VaiTroPhu,
            TrangThai = nguoiDung.TrangThai,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            SoDienThoai = nguoiDung.SoDienThoai,
            AnhDaiDien = nguoiDung.AnhDaiDien,
            MaSinhVien = nguoiDung.SinhVien?.Id,
            MaGiangVien = nguoiDung.GiangVien?.Id,
            MaDoanhNghiep = nguoiDung.NhanVienDn?.MaDoanhNghiep,
            MaNhanVien = nguoiDung.NhanVienDn?.Id,
            VaiTroNoiBo = nguoiDung.NhanVienDn?.VaiTroNoiBo,
            HanDoiMatKhau = hanDoiMatKhau?.HanDoiMatKhau,
            SoNgayConLaiDoiMatKhau = hanDoiMatKhau?.SoNgayConLai,
            QuaHanDoiMatKhau = hanDoiMatKhau?.QuaHan ?? false,
            SapHetHanDoiMatKhau = hanDoiMatKhau?.SapHetHan ?? false,
            CanhBao = hanDoiMatKhau?.CanhBao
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

        var nhanVienDn = await _db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaNguoiDung == nguoiDung.Id)
            .Select(n => new { n.Id, n.VaiTroNoiBo })
            .FirstOrDefaultAsync(cancellationToken);

        var access = _tokens.TaoAccessToken(nguoiDung, maSinhVien, maGiangVien, maDoanhNghiep);
        var refresh = _tokens.TaoRefreshToken(nguoiDung);
        var hanDoiMatKhau = TinhHanDoiMatKhau(nguoiDung);

        return new LoginResponse
        {
            AccessToken = access.Token,
            RefreshToken = refresh.Token,
            AccessTokenHetHan = access.HetHan,
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            HoTen = nguoiDung.HoTen,
            VaiTro = nguoiDung.VaiTro,
            VaiTroPhu = nguoiDung.VaiTroPhu,
            MaSinhVien = maSinhVien,
            MaGiangVien = maGiangVien,
            MaDoanhNghiep = maDoanhNghiep,
            MaNhanVien = nhanVienDn?.Id,
            VaiTroNoiBo = nhanVienDn?.VaiTroNoiBo,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            HanDoiMatKhau = hanDoiMatKhau?.HanDoiMatKhau,
            SoNgayConLaiDoiMatKhau = hanDoiMatKhau?.SoNgayConLai,
            QuaHanDoiMatKhau = hanDoiMatKhau?.QuaHan ?? false,
            SapHetHanDoiMatKhau = hanDoiMatKhau?.SapHetHan ?? false,
            CanhBao = hanDoiMatKhau?.CanhBao
        };
    }

    private static TimeZoneInfo TimMuiGioVietNam()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }

    /// <summary>Ngày hôm nay theo giờ Việt Nam (dùng TimeProvider để test được).</summary>
    private DateOnly NgayHomNay()
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, MuiGioVietNam));
    }

    /// <summary>
    /// Tính hạn đổi mật khẩu lần đầu. Nếu thiếu <c>ngay_cap_tai_khoan</c> thì lấy mốc
    /// <c>ngay_tao</c> (dữ liệu seed/nhập cũ).
    /// </summary>
    private HanDoiMatKhauKetQua? TinhHanDoiMatKhau(NguoiDung nguoiDung)
    {
        var ngayCap = nguoiDung.NgayCapTaiKhoan;

        if (ngayCap is null && nguoiDung.NgayTao != default)
        {
            var ngayTaoVietNam = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(nguoiDung.NgayTao, DateTimeKind.Utc), MuiGioVietNam);
            ngayCap = DateOnly.FromDateTime(ngayTaoVietNam);
        }

        return HanDoiMatKhau.Tinh(
            nguoiDung.PhaiDoiMatKhau,
            ngayCap,
            _soNgayDoiMatKhauLanDau,
            _soNgayCanhBaoTruocHan,
            NgayHomNay());
    }

    private int DocSoNguyen(string khoa, int macDinh, int min, int max)
    {
        var raw = _configuration[khoa];
        return int.TryParse(raw, out var so) ? Math.Clamp(so, min, max) : macDinh;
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
