using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Application.Security;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Auth;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Security;

namespace Ojt.UnitTests;

internal static class TestSupport
{
    public static IConfiguration TaoConfig() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "ojt-test",
            ["Jwt:Audience"] = "ojt-test-client",
            ["Jwt:Key"] = "TEST_KEY_0123456789_0123456789_0123456789",
            ["Jwt:AccessMinutes"] = "30",
            ["Jwt:RefreshDays"] = "7",
            ["Auth:DefaultPassword"] = "Abc123456@",
            ["Auth:SoNgayDoiMatKhauLanDau"] = "7",
            ["Auth:SoNgayCanhBaoTruocHan"] = "2"
        })
        .Build();

    public static AppDbContext TaoDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options);
    }

    public static AuthService TaoAuthService(AppDbContext db, ILoginAttemptTracker? tracker = null, TimeProvider? timeProvider = null)
    {
        var config = TaoConfig();
        tracker ??= new InMemoryLoginAttemptTracker(new MemoryCache(new MemoryCacheOptions()));
        return new AuthService(db, new JwtTokenService(config), tracker, config, timeProvider ?? TimeProvider.System);
    }

    public static async Task<NguoiDung> ThemNguoiDungAsync(
        AppDbContext db,
        string email = "sv001@sv.ute.udn.vn",
        string matKhau = "SinhVien@2026",
        string vaiTro = "SinhVien",
        bool phaiDoiMatKhau = true,
        string trangThai = "HoatDong",
        DateOnly? ngayCapTaiKhoan = null,
        DateTime? ngayTao = null)
    {
        var nguoiDung = new NguoiDung
        {
            HoTen = "Người dùng test",
            Email = email,
            VaiTro = vaiTro,
            MatKhauHash = BCrypt.Net.BCrypt.HashPassword(matKhau, 4),
            PhaiDoiMatKhau = phaiDoiMatKhau,
            TrangThai = trangThai,
            NgayCapTaiKhoan = ngayCapTaiKhoan,
            NgayTao = ngayTao ?? DateTime.UtcNow
        };

        db.NguoiDungs.Add(nguoiDung);
        await db.SaveChangesAsync();
        return nguoiDung;
    }
}

/// <summary>Notifier giả để kiểm tra service có phát thông báo hay không.</summary>
internal sealed class FakeThongBaoNotifier : IThongBaoNotifier
{
    public List<(string MaNguoiDung, string LoaiSuKien, string TieuDe, string? UrlDiDen)> DaGui { get; } = new();

    public Task<ThongBaoResponse?> GuiAsync(
        string maNguoiDung,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null)
    {
        DaGui.Add((maNguoiDung, loaiSuKien, tieuDe, urlDiDen));
        return Task.FromResult<ThongBaoResponse?>(new ThongBaoResponse
        {
            MaThongBao = Guid.NewGuid().ToString(),
            MaNguoiDung = maNguoiDung,
            MaNguoiGui = maNguoiGui,
            LoaiSuKien = loaiSuKien,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            UrlDiDen = urlDiDen,
            DaGuiMail = guiMail
        });
    }

    public async Task<int> GuiNhieuAsync(
        IEnumerable<string> maNguoiDungs,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null)
    {
        var soGui = 0;
        foreach (var maNguoiDung in maNguoiDungs.Distinct())
        {
            await GuiAsync(maNguoiDung, loaiSuKien, tieuDe, noiDung, urlDiDen, guiMail, cancellationToken, maNguoiGui);
            soGui++;
        }

        return soGui;
    }

    public Task<bool> GuiLaiMailHangDoiAsync(object hangDoiMail, CancellationToken cancellationToken = default)
        => Task.FromResult(hangDoiMail is not null);

    public Task XepHangMailAsync(string? maThongBao, string denEmail, string tieuDe, string noiDung, string? urlDiDen, string? tenNguoiNhan, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<bool> GuiLaiMailAsync(string maThongBao, CancellationToken cancellationToken = default)
        => Task.FromResult(DaGui.Any(t => t.TieuDe == maThongBao));

    public Task<int> LapThoiHanLuuTruAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(0);

    public Task<bool> DaGuiTruocDoAsync(
        string maNguoiDung,
        string loaiSuKien,
        string? urlDiDen,
        CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}

/// <summary>Tracker giả để kiểm tra ngưỡng khóa tài khoản.</summary>
internal sealed class FakeLoginAttemptTracker : ILoginAttemptTracker
{
    private readonly int _soLanTraVe;
    private readonly bool _dangKhoa;

    public FakeLoginAttemptTracker(int soLanTraVe, bool dangKhoa = false)
    {
        _soLanTraVe = soLanTraVe;
        _dangKhoa = dangKhoa;
    }

    public bool DangBiKhoa(string khoa, out TimeSpan conLai)
    {
        conLai = _dangKhoa ? TimeSpan.FromMinutes(10) : TimeSpan.Zero;
        return _dangKhoa;
    }

    public int GhiNhanSai(string khoa) => _soLanTraVe;

    public void Reset(string khoa) { }
}

/// <summary>TimeProvider cố định để test hạn đổi mật khẩu.</summary>
internal sealed class FakeTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FakeTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public string? MaNguoiDung { get; init; } = Guid.NewGuid().ToString();
    public string? Email => "admin@ute.udn.vn";
    public string? VaiTro { get; init; } = "Admin";
    public string? VaiTroPhu { get; init; }
    public IReadOnlyList<string> CacVaiTro => new[] { VaiTro ?? string.Empty }
        .Concat((VaiTroPhu ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        .Where(v => !string.IsNullOrWhiteSpace(v))
        .Distinct(StringComparer.Ordinal)
        .ToArray();
    public string? MaSinhVien { get; init; }
    public string? MaGiangVien { get; init; }
    public string? MaDoanhNghiep { get; init; }
    public string? IpAddress => "127.0.0.1";
    public bool IsAuthenticated => true;
    public bool IsInRole(string vaiTro) => CacVaiTro.Contains(vaiTro, StringComparer.Ordinal);
}
