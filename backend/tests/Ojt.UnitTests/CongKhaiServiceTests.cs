using Ojt.Application.Public;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Public;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Dữ liệu công khai cho trang chủ: chỉ trả bài đã duyệt/còn hạn/còn chỉ tiêu,
/// không lộ dữ liệu của đợt đã kết thúc.
/// </summary>
public class CongKhaiServiceTests
{
    private sealed class ThoiDiemCoDinh(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly TimeProvider HomNay = new ThoiDiemCoDinh(
        new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero));

    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt DotMo { get; init; }
        public required DoanhNghiep DoanhNghiep { get; init; }
        public required BaiTuyenDung BaiHopLe { get; init; }
    }

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var dotMo = new DotOjt
        {
            TenDot = "Thực tập tốt nghiệp HK1 2026-2027",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 11, 23),
            NgayKetThuc = new DateOnly(2027, 3, 23),
            HanUngTuyen = new DateOnly(2026, 12, 20),
            TrangThai = TrangThaiDotOjt.DangDienRa
        };
        var dotKetThuc = new DotOjt
        {
            TenDot = "Đợt đã kết thúc",
            HocKy = "HK2",
            NamHoc = "2025-2026",
            NgayBatDau = new DateOnly(2026, 1, 5),
            NgayKetThuc = new DateOnly(2026, 5, 30),
            TrangThai = TrangThaiDotOjt.DaKetThuc
        };
        var doanhNghiep = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty TNHH Giải pháp số",
            MaSoThue = "0401234567",
            LinhVuc = "Công nghệ thông tin",
            AnhLogo = "/logo-dn.png"
        };

        db.DotOjts.AddRange(dotMo, dotKetThuc);
        db.DoanhNghieps.Add(doanhNghiep);

        var hopLe = new BaiTuyenDung
        {
            MaDot = dotMo.Id,
            MaDoanhNghiep = doanhNghiep.Id,
            TenViTri = "Thực tập sinh Backend .NET",
            DiaDiem = "Đà Nẵng",
            SoLuong = 3,
            SoLuongConLai = 2,
            HanNopUngTuyen = new DateOnly(2026, 12, 31),
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen,
            NgayDuyet = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc)
        };

        db.BaiTuyenDungs.AddRange(
            hopLe,
            new BaiTuyenDung
            {
                MaDot = dotMo.Id,
                MaDoanhNghiep = doanhNghiep.Id,
                TenViTri = "Bài chưa duyệt",
                SoLuong = 1,
                SoLuongConLai = 1,
                HanNopUngTuyen = new DateOnly(2026, 12, 31),
                TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet,
                TrangThaiTuyen = TrangThaiTuyen.DangTuyen
            },
            new BaiTuyenDung
            {
                MaDot = dotMo.Id,
                MaDoanhNghiep = doanhNghiep.Id,
                TenViTri = "Bài đã đóng",
                SoLuong = 1,
                SoLuongConLai = 0,
                HanNopUngTuyen = new DateOnly(2026, 12, 31),
                TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
                TrangThaiTuyen = TrangThaiTuyen.DaDong
            },
            new BaiTuyenDung
            {
                MaDot = dotMo.Id,
                MaDoanhNghiep = doanhNghiep.Id,
                TenViTri = "Bài hết hạn nộp",
                SoLuong = 1,
                SoLuongConLai = 1,
                HanNopUngTuyen = new DateOnly(2026, 12, 1),
                TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
                TrangThaiTuyen = TrangThaiTuyen.DangTuyen
            },
            new BaiTuyenDung
            {
                MaDot = dotKetThuc.Id,
                MaDoanhNghiep = doanhNghiep.Id,
                TenViTri = "Bài của đợt đã kết thúc",
                SoLuong = 1,
                SoLuongConLai = 1,
                HanNopUngTuyen = new DateOnly(2027, 1, 10),
                TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
                TrangThaiTuyen = TrangThaiTuyen.DangTuyen
            });

        db.SinhViens.AddRange(
            new SinhVien { MaNguoiDung = Guid.NewGuid().ToString(), MaSoSinhVien = "SV001" },
            new SinhVien { MaNguoiDung = Guid.NewGuid().ToString(), MaSoSinhVien = "SV002" });

        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            DotMo = dotMo,
            DoanhNghiep = doanhNghiep,
            BaiHopLe = hopLe
        };
    }

    [Fact]
    public async Task BaiTuyenDung_ChiTraBaiDaDuyetConChiTieuConHanVaDotDangMo()
    {
        var boiCanh = await ChuanBiAsync();
        var service = new CongKhaiService(boiCanh.Db, HomNay);

        var data = await service.BaiTuyenDungAsync();

        var bai = Assert.Single(data);
        Assert.Equal(boiCanh.BaiHopLe.Id, bai.MaBai);
        Assert.Equal("Thực tập sinh Backend .NET", bai.TenViTri);
        Assert.Equal(boiCanh.DoanhNghiep.TenDoanhNghiep, bai.TenDoanhNghiep);
        Assert.Equal(boiCanh.DotMo.TenDot, bai.TenDot);
        Assert.Equal("/logo-dn.png", bai.AnhLogo);
        Assert.Equal(2, bai.SoLuongConLai);
        // Hạn hiển thị là hạn hiệu lực: sớm hơn giữa hạn nộp bài (31/12) và hạn đợt (20/12).
        Assert.Equal(new DateOnly(2026, 12, 20), bai.HanNopUngTuyen);
    }

    [Fact]
    public async Task DotDangMo_KhongTraDotDaKetThuc_VaDemDungBaiConHan()
    {
        var boiCanh = await ChuanBiAsync();
        var service = new CongKhaiService(boiCanh.Db, HomNay);

        var data = await service.DotDangMoAsync();

        var dot = Assert.Single(data);
        Assert.Equal(boiCanh.DotMo.Id, dot.MaDot);
        Assert.Equal(TrangThaiDotOjt.DangDienRa, dot.TrangThai);
        Assert.Equal(1, dot.SoBaiTuyenDung);
    }

    [Fact]
    public async Task TongQuan_DemDungSoLieuCongKhai()
    {
        var boiCanh = await ChuanBiAsync();
        var service = new CongKhaiService(boiCanh.Db, HomNay);

        var data = await service.TongQuanAsync();

        Assert.Equal(2, data.SoSinhVien);
        Assert.Equal(1, data.SoDoanhNghiep);
        Assert.Equal(1, data.SoDotDangMo);
        Assert.Equal(1, data.SoBaiDangTuyen);
    }
}
