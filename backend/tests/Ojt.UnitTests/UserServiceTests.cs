using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;
using Ojt.Infrastructure.Audit;
using Ojt.Infrastructure.Users;

namespace Ojt.UnitTests;

public class UserServiceTests
{
    private static UserService TaoService(Application.Common.IAppDbContext db, ICurrentUser? currentUser = null)
    {
        var config = TestSupport.TaoConfig();
        var cu = currentUser ?? new FakeCurrentUser { VaiTro = VaiTro.Admin };
        return new UserService(db, cu, new AuditLogger(db), config);
    }

    private static TaoNguoiDungRequest YeuCauSinhVien(string email = "sv999@sv.ute.udn.vn", string mssv = "2112345") => new()
    {
        HoTen = "Sinh Viên Mới",
        Email = email,
        VaiTro = VaiTro.SinhVien,
        HoSo = new HoSoRequest
        {
            MaSoSinhVien = mssv,
            Lop = "21CNTT1",
            Khoa = "Khoa Công nghệ số",
            NganhHoc = "Công nghệ thông tin"
        }
    };

    [Fact]
    public async Task TaoSinhVien_ThanhCong_TaoKemHoSoVaBatDoiMatKhau()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ketQua = await service.TaoAsync(YeuCauSinhVien());

        Assert.True(ketQua.PhaiDoiMatKhau);
        Assert.Equal("Ojt@2026", ketQua.MatKhauBanDau);

        var sinhVien = await db.SinhViens.FirstOrDefaultAsync(s => s.MaNguoiDung == ketQua.MaNguoiDung);
        Assert.NotNull(sinhVien);
        Assert.Equal("2112345", sinhVien!.MaSoSinhVien);

        // Mật khẩu phải được hash, không lưu plaintext
        var nguoiDung = await db.NguoiDungs.FindAsync(ketQua.MaNguoiDung);
        Assert.NotEqual("Ojt@2026", nguoiDung!.MatKhauHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Ojt@2026", nguoiDung.MatKhauHash));

        // Có ghi audit log THEM
        Assert.True(await db.NhatKyHeThongs.AnyAsync(l => l.HanhDong == HanhDong.Them));
    }

    [Fact]
    public async Task TaoSinhVien_EmailSaiDomain_TraVe422()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaoAsync(YeuCauSinhVien(email: "sinhvien@gmail.com")));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Tao_EmailTrung_TraVe409()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db, email: "sv999@sv.ute.udn.vn");
        var service = TaoService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(YeuCauSinhVien()));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("Email", ex.Message);
    }

    [Fact]
    public async Task Tao_MaSoSinhVienTrung_TraVe409()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(YeuCauSinhVien());
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaoAsync(YeuCauSinhVien(email: "sv998@sv.ute.udn.vn")));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task KhoaTaiKhoan_ChuyenTrangThaiVaGhiAudit()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(YeuCauSinhVien());

        await service.KhoaAsync(tao.MaNguoiDung, new KhoaTaiKhoanRequest { LyDo = "Vi phạm nội quy" });

        var nguoiDung = await db.NguoiDungs.FindAsync(tao.MaNguoiDung);
        Assert.Equal(TrangThaiNguoiDung.DaKhoa, nguoiDung!.TrangThai);
        Assert.Equal("Vi phạm nội quy", nguoiDung.LyDoKhoa);
        Assert.True(await db.NhatKyHeThongs.AnyAsync(l => l.MoTa == "Khóa tài khoản"));

        // Khóa lần 2 -> 409
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.KhoaAsync(tao.MaNguoiDung, new KhoaTaiKhoanRequest { LyDo = "Khóa lại" }));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task XoaMem_TaiKhoanKhongConTrongDanhSach()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(YeuCauSinhVien());

        await service.XoaAsync(tao.MaNguoiDung);

        var danhSach = await service.DanhSachAsync(new NguoiDungQuery());
        Assert.DoesNotContain(danhSach.Items, x => x.MaNguoiDung == tao.MaNguoiDung);
    }

    [Fact]
    public async Task DanhSach_LocTheoVaiTro_TraVeDungSoLuong()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(YeuCauSinhVien());
        await TestSupport.ThemNguoiDungAsync(db, email: "gv999@gv.ute.udn.vn", vaiTro: VaiTro.GiangVien);

        var ketQua = await service.DanhSachAsync(new NguoiDungQuery { VaiTro = VaiTro.GiangVien });

        Assert.Single(ketQua.Items);
        Assert.Equal(VaiTro.GiangVien, ketQua.Items[0].VaiTro);
    }
}
