using Microsoft.EntityFrameworkCore;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Companies;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Thống kê doanh nghiệp theo kỳ + tài khoản đăng nhập (nợ UI Đợt 1): đếm nhóm, kỳ gần nhất, cảnh báo tài khoản.</summary>
public class DoanhNghiepThongKeTests
{
    private static DoanhNghiepService TaoService(Ojt.Infrastructure.Data.AppDbContext db)
        => new(db, new FakeCurrentUser { VaiTro = VaiTro.Admin }, new FakeAuditLogger(),
            new FakeEmailSender(), new FakeThongBaoNotifier(), TestSupport.TaoConfig());

    private static NguoiDung TaoNguoiDung(string hoTen, string email, string vaiTro, string? matKhauHash = "hash") => new()
    {
        HoTen = hoTen,
        Email = email,
        VaiTro = vaiTro,
        MatKhauHash = matKhauHash,
        TrangThai = TrangThaiNguoiDung.HoatDong,
        PhaiDoiMatKhau = false
    };

    [Fact]
    public async Task DanhSach_DemPhienBaiKyGanNhatVaTaiKhoanDangNhap()
    {
        var db = TestSupport.TaoDb();

        var dotCu = new DotOjt
        {
            TenDot = "Đợt cũ HK1",
            HocKy = "HK1",
            NamHoc = "2025-2026",
            NgayBatDau = new DateOnly(2025, 9, 1),
            NgayKetThuc = new DateOnly(2025, 12, 31)
        };
        var dotMoi = new DotOjt
        {
            TenDot = "Đợt mới HK2",
            HocKy = "HK2",
            NamHoc = "2025-2026",
            NgayBatDau = new DateOnly(2026, 1, 5),
            NgayKetThuc = new DateOnly(2026, 5, 30)
        };
        db.DotOjts.AddRange(dotCu, dotMoi);

        var dn1 = new DoanhNghiep { TenDoanhNghiep = "Công ty Thống Kê", MaSoThue = "0311111111", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        var dn2 = new DoanhNghiep { TenDoanhNghiep = "Công ty Chỉ Mentor Chưa Đăng Nhập", MaSoThue = "0322222222", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        var dn3 = new DoanhNghiep { TenDoanhNghiep = "Công ty Trống", MaSoThue = "0333333333", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        db.DoanhNghieps.AddRange(dn1, dn2, dn3);
        await db.SaveChangesAsync();

        var t1 = new DateTime(2026, 1, 10, 8, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 2, 10, 8, 0, 0, DateTimeKind.Utc);
        var t3 = new DateTime(2026, 3, 10, 8, 0, 0, DateTimeKind.Utc);

        // DN1: 2 phiên còn sống (1 ở đợt cũ, 1 ở đợt mới là phiên mới nhất) + 1 phiên đã xoá mềm (không tính,
        // và không được thắng kỳ gần nhất dù NgayTao mới nhất).
        db.PhienOjts.Add(new PhienOjt { MaDot = dotCu.Id, MaSinhVien = "sv-1", MaDoanhNghiep = dn1.Id, NgayTao = t1 });
        db.PhienOjts.Add(new PhienOjt { MaDot = dotMoi.Id, MaSinhVien = "sv-2", MaDoanhNghiep = dn1.Id, NgayTao = t2 });
        db.PhienOjts.Add(new PhienOjt { MaDot = dotCu.Id, MaSinhVien = "sv-3", MaDoanhNghiep = dn1.Id, NgayTao = t3, DaXoa = true });

        // DN1: 1 bài ở đợt cũ + 1 bài đã xoá mềm ở đợt mới (không tính).
        db.BaiTuyenDungs.Add(new BaiTuyenDung { MaDot = dotCu.Id, MaDoanhNghiep = dn1.Id, TenViTri = "Tin cũ", NgayTao = t1 });
        db.BaiTuyenDungs.Add(new BaiTuyenDung { MaDot = dotMoi.Id, MaDoanhNghiep = dn1.Id, TenViTri = "Tin đã xoá", NgayTao = t3, DaXoa = true });
        await db.SaveChangesAsync();

        // HR DN1 đăng nhập được (có hash) → tính 1; hồ sơ mentor hash NULL → không tính.
        var hr = TaoNguoiDung("HR Thống Kê", "hr@thongke.vn", VaiTro.NhanVienDN);
        var mentorChuaDangNhap = TaoNguoiDung("Mentor Chưa Đăng Nhập", "mentor-xyz@ojt.local", VaiTro.NhanVienDN, matKhauHash: null);
        db.NguoiDungs.AddRange(hr, mentorChuaDangNhap);
        await db.SaveChangesAsync();
        db.NhanVienDns.AddRange(
            new NhanVienDn { MaDoanhNghiep = dn1.Id, MaNguoiDung = hr.Id, VaiTroNoiBo = VaiTroNoiBo.Hr },
            new NhanVienDn { MaDoanhNghiep = dn1.Id, MaNguoiDung = mentorChuaDangNhap.Id, VaiTroNoiBo = VaiTroNoiBo.Mentor });
        db.NhanVienDns.Add(new NhanVienDn { MaDoanhNghiep = dn2.Id, MaNguoiDung = null, VaiTroNoiBo = VaiTroNoiBo.Mentor });
        await db.SaveChangesAsync();

        var ds = await TaoService(db).DanhSachAsync(null);

        var dn1Kq = Assert.Single(ds, d => d.MaDoanhNghiep == dn1.Id);
        Assert.Equal(2, dn1Kq.SoPhienDaNhan);
        Assert.Equal(1, dn1Kq.SoBaiTuyenDung);
        Assert.Equal("Đợt mới HK2", dn1Kq.KyHoatDongGanNhat);
        Assert.Equal(1, dn1Kq.SoTaiKhoanDangNhap);
        Assert.Equal(0, dn1Kq.SoFeedback);
        Assert.Null(dn1Kq.DiemUyTin);

        var dn2Kq = Assert.Single(ds, d => d.MaDoanhNghiep == dn2.Id);
        Assert.Equal(0, dn2Kq.SoTaiKhoanDangNhap);

        var dn3Kq = Assert.Single(ds, d => d.MaDoanhNghiep == dn3.Id);
        Assert.Equal(0, dn3Kq.SoPhienDaNhan);
        Assert.Equal(0, dn3Kq.SoBaiTuyenDung);
        Assert.Null(dn3Kq.KyHoatDongGanNhat);
        Assert.Equal(0, dn3Kq.SoTaiKhoanDangNhap);
    }
}
