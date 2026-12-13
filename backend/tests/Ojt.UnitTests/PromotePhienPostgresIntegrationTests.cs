using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Audit;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// INTEGRATION TEST trên PostgreSQL THẬT cho DatPhienChinhAsync (lỗi checker vòng 2A):
/// partial unique chỉ được PostgreSQL enforce theo từng statement — InMemory không bắt được.
///
/// Chỉ chạy khi biến môi trường OJT_PROMOTE_PG_CONNECTION được đặt (ví dụ:
/// Host=127.0.0.1;Port=5433;Database=ojt_test_promote;Username=postgres;Password=postgres
/// và database tạm đã áp schema.sql + 3 migration 20261213 theo thứ tự).
/// Không đặt biến này thì test kết thúc sớm (skip an toàn, suite thường vẫn xanh).
/// </summary>
[Trait("Category", "IntegrationPostgres")]
public class PromotePhienPostgresIntegrationTests
{
    private const string MaDot = "11111111-1111-1111-1111-111111111111";
    private const string MaDn = "44444444-4444-4444-4444-444444444441";
    private const string MaTbm = "33333333-3333-3333-3333-333333333301";

    private const string MaSv1User = "22222222-2222-2222-2222-222222222201";
    private const string MaSv1 = "22222222-2222-2222-2222-222222222202";
    private const string MaPhienChinh1 = "55555555-5555-5555-5555-555555555501";
    private const string MaPhienPhu1 = "55555555-5555-5555-5555-555555555502";

    private const string MaSv2User = "22222222-2222-2222-2222-222222222203";
    private const string MaSv2 = "22222222-2222-2222-2222-222222222204";
    private const string MaPhienChinh2 = "55555555-5555-5555-5555-555555555503";
    private const string MaPhienPhu2 = "55555555-5555-5555-5555-555555555504";

    private static string? LayConnectionString()
    {
        var conn = Environment.GetEnvironmentVariable("OJT_PROMOTE_PG_CONNECTION");
        return string.IsNullOrWhiteSpace(conn) ? null : conn;
    }

    private static AppDbContext TaoDb(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new AppDbContext(options);
    }

    private static FakeCurrentUser TruongBoMon() => new()
    {
        MaNguoiDung = MaTbm,
        VaiTro = VaiTro.TrungBoMon
    };

    private static PhienOjtService TaoService(AppDbContext db)
        => new(db, TruongBoMon(), new AuditLogger(db), TestSupport.TaoConfig());

    /// <summary>Xoá dữ liệu seed của các lần chạy trước (theo đúng thứ tự FK) để test chạy lại được.</summary>
    private static async Task DonDepAsync(AppDbContext db)
    {
        var cacPhien = new[] { MaPhienChinh1, MaPhienPhu1, MaPhienChinh2, MaPhienPhu2 };
        await db.NhatKyHeThongs.IgnoreQueryFilters()
            .Where(n => n.MaNguoiDung == MaTbm)
            .ExecuteDeleteAsync();

        var phiens = await db.PhienOjts.IgnoreQueryFilters()
            .Where(p => cacPhien.Contains(p.Id))
            .ToListAsync();
        db.PhienOjts.RemoveRange(phiens);

        var cacSv = new[] { MaSv1, MaSv2 };
        var sinhViens = await db.SinhViens.IgnoreQueryFilters()
            .Where(s => cacSv.Contains(s.Id))
            .ToListAsync();
        db.SinhViens.RemoveRange(sinhViens);

        var cacNguoiDung = new[] { MaSv1User, MaSv2User, MaTbm };
        var nguoiDungs = await db.NguoiDungs.IgnoreQueryFilters()
            .Where(n => cacNguoiDung.Contains(n.Id))
            .ToListAsync();
        db.NguoiDungs.RemoveRange(nguoiDungs);

        if (await db.DotOjts.IgnoreQueryFilters().AnyAsync(d => d.Id == MaDot))
        {
            var dot = await db.DotOjts.IgnoreQueryFilters().FirstAsync(d => d.Id == MaDot);
            db.DotOjts.Remove(dot);
        }

        if (await db.DoanhNghieps.IgnoreQueryFilters().AnyAsync(d => d.Id == MaDn))
        {
            var dn = await db.DoanhNghieps.IgnoreQueryFilters().FirstAsync(d => d.Id == MaDn);
            db.DoanhNghieps.Remove(dn);
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedNenAsync(AppDbContext db)
    {
        db.DotOjts.Add(new DotOjt
        {
            Id = MaDot,
            TenDot = "Đợt test promote",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = TrangThaiDotOjt.DangDienRa
        });
        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDn,
            TenDoanhNghiep = "Công ty Test Promote",
            MaSoThue = "0399999999",
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        });
        db.NguoiDungs.Add(new NguoiDung
        {
            Id = MaTbm,
            HoTen = "Trưởng bộ môn test",
            Email = "tbm-test@ute.udn.vn",
            VaiTro = VaiTro.TrungBoMon,
            TrangThai = TrangThaiNguoiDung.HoatDong
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedSinhVienAsync(
        AppDbContext db, string maUser, string maSv, string mssv, string email,
        string maPhienChinh, string trangThaiChinh, string maPhienPhu)
    {
        db.NguoiDungs.Add(new NguoiDung
        {
            Id = maUser,
            HoTen = "Sinh viên test " + mssv,
            Email = email,
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        });
        db.SinhViens.Add(new SinhVien
        {
            Id = maSv,
            MaNguoiDung = maUser,
            MaSoSinhVien = mssv
        });
        db.PhienOjts.Add(new PhienOjt
        {
            Id = maPhienChinh,
            MaDot = MaDot,
            MaSinhVien = maSv,
            MaDoanhNghiep = MaDn,
            TrangThai = trangThaiChinh,
            LaPhienChinh = true
        });
        db.PhienOjts.Add(new PhienOjt
        {
            Id = maPhienPhu,
            MaDot = MaDot,
            MaSinhVien = maSv,
            MaDoanhNghiep = MaDn,
            TrangThai = TrangThaiPhienOjt.DangThucTap,
            LaPhienChinh = false
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Promote_KhiChinhCuDaRut_ThanhCongTrenPostgresThat()
    {
        var conn = LayConnectionString();
        if (conn is null) return; // Skip an toàn khi không có Postgres thật.

        await using var db = TaoDb(conn);
        await DonDepAsync(db);
        await SeedNenAsync(db);
        await SeedSinhVienAsync(db, MaSv1User, MaSv1, "SVPROMO1", "svpromo1@sv.ute.udn.vn",
            MaPhienChinh1, TrangThaiPhienOjt.Rut, MaPhienPhu1);

        var kq = await TaoService(db).DatPhienChinhAsync(MaPhienPhu1);

        Assert.True(kq.LaPhienChinh);

        var cacPhien = await db.PhienOjts.AsNoTracking()
            .Where(p => p.MaSinhVien == MaSv1 && p.MaDot == MaDot)
            .ToListAsync();
        Assert.Single(cacPhien.Where(p => p.LaPhienChinh));
        Assert.Equal(MaPhienPhu1, cacPhien.Single(p => p.LaPhienChinh).Id);
        Assert.False(cacPhien.Single(p => p.Id == MaPhienChinh1).LaPhienChinh);
    }

    [Fact]
    public async Task Promote_KhiChinhDangThucTap_Tra409TrenPostgresThat()
    {
        var conn = LayConnectionString();
        if (conn is null) return; // Skip an toàn khi không có Postgres thật.

        await using var db = TaoDb(conn);
        await DonDepAsync(db);
        await SeedNenAsync(db);
        await SeedSinhVienAsync(db, MaSv2User, MaSv2, "SVPROMO2", "svpromo2@sv.ute.udn.vn",
            MaPhienChinh2, TrangThaiPhienOjt.DangThucTap, MaPhienPhu2);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(db).DatPhienChinhAsync(MaPhienPhu2));

        Assert.Equal(409, ex.StatusCode);

        var phienPhu = await db.PhienOjts.AsNoTracking().FirstAsync(p => p.Id == MaPhienPhu2);
        Assert.False(phienPhu.LaPhienChinh);
    }
}
