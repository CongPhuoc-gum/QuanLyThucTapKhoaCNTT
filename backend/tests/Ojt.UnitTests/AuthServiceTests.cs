using Ojt.Application.Auth.Dtos;
using Ojt.Application.Common;
using Ojt.Domain.Constants;

namespace Ojt.UnitTests;

public class AuthServiceTests
{
    [Fact]
    public async Task DangNhap_ThanhCong_TraVeAccessVaRefreshToken()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        var ketQua = await auth.LoginAsync(
            new LoginRequest { Email = "SV001@sv.ute.udn.vn", MatKhau = "SinhVien@2026" }, "127.0.0.1");

        Assert.False(string.IsNullOrWhiteSpace(ketQua.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(ketQua.RefreshToken));
        Assert.True(ketQua.PhaiDoiMatKhau);
        Assert.Equal(VaiTro.SinhVien, ketQua.VaiTro);
        Assert.True(ketQua.AccessTokenHetHan > DateTime.UtcNow);
    }

    [Fact]
    public async Task DangNhap_SaiMatKhau4Lan_TraVe401()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        for (var i = 0; i < 4; i++)
        {
            var ex = await Assert.ThrowsAsync<AppException>(() =>
                auth.LoginAsync(new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "sai-mat-khau" }, "127.0.0.1"));

            Assert.Equal(401, ex.StatusCode);
        }
    }

    [Fact]
    public async Task DangNhap_SaiMatKhau5Lan_KhoaTam15Phut_423()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        AppException? cuoiCung = null;
        for (var i = 0; i < 5; i++)
        {
            cuoiCung = await Assert.ThrowsAsync<AppException>(() =>
                auth.LoginAsync(new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "sai-mat-khau" }, "127.0.0.1"));
        }

        Assert.NotNull(cuoiCung);
        Assert.Equal(423, cuoiCung!.StatusCode);
    }

    [Fact]
    public async Task DangNhap_Sai10Lan_TaiKhoanChuyenSangTamKhoa()
    {
        await using var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db);

        // Giả lập bộ đếm đã chạm ngưỡng 10 lần
        var auth = TestSupport.TaoAuthService(db, new FakeLoginAttemptTracker(soLanTraVe: 10));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "sai-mat-khau" }, "127.0.0.1"));

        Assert.Equal(423, ex.StatusCode);

        var trongDb = await db.NguoiDungs.FindAsync(nguoiDung.Id);
        Assert.Equal(TrangThaiNguoiDung.TamKhoa, trongDb!.TrangThai);
    }

    [Fact]
    public async Task DangNhap_TaiKhoanDaKhoa_TraVe403()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db, trangThai: TrangThaiNguoiDung.DaKhoa);
        var auth = TestSupport.TaoAuthService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "SinhVien@2026" }, "127.0.0.1"));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DangNhap_EmailKhongTonTai_TraVe401()
    {
        await using var db = TestSupport.TaoDb();
        var auth = TestSupport.TaoAuthService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            auth.LoginAsync(new LoginRequest { Email = "khongton@sv.ute.udn.vn", MatKhau = "abc12345" }, "127.0.0.1"));

        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]
    public async Task DoiMatKhau_ThanhCong_BoCoPhaiDoiMatKhau()
    {
        await using var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        await auth.DoiMatKhauAsync(nguoiDung.Id, new ChangePasswordRequest
        {
            MatKhauCu = "SinhVien@2026",
            MatKhauMoi = "MatKhauMoi@2026"
        });

        var trongDb = await db.NguoiDungs.FindAsync(nguoiDung.Id);
        Assert.False(trongDb!.PhaiDoiMatKhau);
        Assert.True(BCrypt.Net.BCrypt.Verify("MatKhauMoi@2026", trongDb.MatKhauHash));

        // Đăng nhập lại bằng mật khẩu mới
        var ketQua = await auth.LoginAsync(
            new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "MatKhauMoi@2026" }, "127.0.0.1");
        Assert.False(ketQua.PhaiDoiMatKhau);
    }

    [Fact]
    public async Task DoiMatKhau_SaiMatKhauCu_TraVe401()
    {
        await using var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => auth.DoiMatKhauAsync(nguoiDung.Id, new ChangePasswordRequest
        {
            MatKhauCu = "sai-mat-khau",
            MatKhauMoi = "MatKhauMoi@2026"
        }));

        Assert.Equal(401, ex.StatusCode);
    }

    [Fact]
    public async Task DoiMatKhau_TrungMatKhauCu_TraVe422()
    {
        await using var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => auth.DoiMatKhauAsync(nguoiDung.Id, new ChangePasswordRequest
        {
            MatKhauCu = "SinhVien@2026",
            MatKhauMoi = "SinhVien@2026"
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Refresh_TokenHopLe_CapLaiAccessToken()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db);
        var auth = TestSupport.TaoAuthService(db);

        var dangNhap = await auth.LoginAsync(
            new LoginRequest { Email = "sv001@sv.ute.udn.vn", MatKhau = "SinhVien@2026" }, "127.0.0.1");

        var moi = await auth.RefreshAsync(dangNhap.RefreshToken, "127.0.0.1");

        Assert.False(string.IsNullOrWhiteSpace(moi.AccessToken));
        Assert.Equal(dangNhap.MaNguoiDung, moi.MaNguoiDung);
    }

    [Fact]
    public async Task Refresh_TokenKhongHopLe_TraVe401()
    {
        await using var db = TestSupport.TaoDb();
        var auth = TestSupport.TaoAuthService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => auth.RefreshAsync("token-rac", "127.0.0.1"));

        Assert.Equal(401, ex.StatusCode);
    }
}
