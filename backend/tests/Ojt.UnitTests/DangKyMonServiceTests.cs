using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Recruitment;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử đăng ký học phần theo đợt (P2.7): import danh sách HKDN/TTTN,
/// tự tạo tài khoản sinh viên còn thiếu, chống trùng và quyền xem của sinh viên.
/// </summary>
public class DangKyMonServiceTests
{
    private const string MaHocPhanHkdn = "abababab-0000-0000-0000-000000000001";
    private const string MaHocPhanTttn = "abababab-0000-0000-0000-000000000002";

    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt Dot { get; init; }
        public required HocPhan Hkdn { get; init; }
        public required HocPhan Tttn { get; init; }
        public required SinhVien SinhVien { get; init; }
    }

    private static async Task<BoiCanh> ChuanBiAsync(string trangThaiDot = TrangThaiDotOjt.DangDienRa)
    {
        var db = TestSupport.TaoDb();

        var dot = new DotOjt
        {
            TenDot = "Đợt đăng ký môn",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = trangThaiDot
        };
        db.DotOjts.Add(dot);

        var hkdn = new HocPhan
        {
            Id = MaHocPhanHkdn,
            TenHocPhan = "Học kỳ doanh nghiệp",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            MaQldt = "5505333",
            SoTinChi = 3
        };
        var tttn = new HocPhan
        {
            Id = MaHocPhanTttn,
            TenHocPhan = "Thực tập tốt nghiệp",
            LoaiMon = LoaiHocPhan.ThucTapTotNghiep,
            MaQldt = "5505327",
            SoTinChi = 6
        };
        db.HocPhans.AddRange(hkdn, tttn);

        var nguoiDung = new NguoiDung
        {
            HoTen = "Sinh viên cũ",
            Email = "sv001@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDung);

        var sinhVien = new SinhVien
        {
            MaNguoiDung = nguoiDung.Id,
            MaSoSinhVien = "SV001",
            Lop = "20TCLC1",
            Khoa = "Khoa Công nghệ thông tin",
            NguoiDung = nguoiDung
        };
        db.SinhViens.Add(sinhVien);

        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            Dot = dot,
            Hkdn = hkdn,
            Tttn = tttn,
            SinhVien = sinhVien
        };
    }

    private static DangKyMonService TaoService(BoiCanh c, ICurrentUser? nguoiDung = null, FakeThongBaoNotifier? notifier = null)
        => new(c.Db, nguoiDung ?? GiaoVu(), new FakeAuditLogger(), TestSupport.TaoConfig(),
            notifier ?? new FakeThongBaoNotifier());

    private static FakeCurrentUser GiaoVu() => new() { VaiTro = VaiTro.GiaoVu };

    private static readonly Dictionary<string, string> MaQldtMacDinh = new()
    {
        [MaHocPhanHkdn] = "5505333",
        [MaHocPhanTttn] = "5505327"
    };

    private static ImportDangKyMonRequest Request(
        string maHocPhan,
        params DongImportDangKyMon[] danhSach) => new()
    {
        MaHocPhan = maHocPhan,
        TenFile = "dang-ky.xlsx",
        DanhSach = danhSach.Select(d =>
        {
            d.MaMonQldt ??= MaQldtMacDinh.GetValueOrDefault(maHocPhan);
            return d;
        }).ToList()
    };

    private static DongImportDangKyMon Dong(
        int dong,
        string mssv,
        string? hoTen = null,
        string? lop = null) => new()
    {
        Dong = dong,
        MaSoSinhVien = mssv,
        HoTen = hoTen,
        Lop = lop
    };

    // -------------------------------------------------------------------
    // Import
    // -------------------------------------------------------------------

    [Fact]
    public async Task Import_ThieuHoacSaiMaMonQldt_BaoLoiDong_KhongImport()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);

        var kq = await service.ImportAsync(c.Dot.Id, new ImportDangKyMonRequest
        {
            MaHocPhan = MaHocPhanHkdn,
            TenFile = "dang-ky.xlsx",
            DanhSach = new List<DongImportDangKyMon>
            {
                new() { Dong = 2, MaSoSinhVien = "SV001", MaMonQldt = null },
                new() { Dong = 3, MaSoSinhVien = "SV002", HoTen = "SV Hai", MaMonQldt = "5505327" },
                new() { Dong = 4, MaSoSinhVien = "SV003", HoTen = "SV Ba", MaMonQldt = "KD5505333" }
            }
        });

        Assert.Equal(3, kq.TongSoDong);
        Assert.Equal(1, kq.ThanhCong);
        Assert.Equal(2, kq.ThatBai);
        Assert.Contains(kq.Loi, x => x.Contains("Dòng 2") && x.Contains("Thiếu Mã môn"));
        Assert.Contains(kq.Loi, x => x.Contains("Dòng 3") && x.Contains("không khớp"));
        Assert.Equal(1, await c.Db.DangKyMons.CountAsync());
    }

    [Fact]
    public async Task Import_DangKyMoi_GuiThongBao_DongTrungBoQua_KhongGuiThem()
    {
        var c = await ChuanBiAsync();
        var notifier = new FakeThongBaoNotifier();
        var service = TaoService(c, notifier: notifier);

        var kq1 = await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));
        Assert.Equal(1, kq1.ThanhCong);
        Assert.Contains(notifier.DaGui, x => x.MaNguoiDung == c.SinhVien.MaNguoiDung);
        var soThongBaoSauLanMot = notifier.DaGui.Count;

        // Import lại cùng dòng → bỏ qua trùng, không gửi thêm thông báo.
        var kq2 = await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));
        Assert.Equal(1, kq2.BoQua);
        Assert.Equal(soThongBaoSauLanMot, notifier.DaGui.Count);
    }

    [Fact]
    public async Task Import_DongHopLe_DangKyVaTuTaoTaiKhoanConThieu()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);

        var kq = await service.ImportAsync(c.Dot.Id, Request(
            MaHocPhanHkdn,
            Dong(2, "SV001"),
            Dong(3, "SV002", "Sinh viên mới", "20TCLC2")));

        Assert.Equal(2, kq.TongSoDong);
        Assert.Equal(2, kq.ThanhCong);
        Assert.Equal(0, kq.ThatBai);
        Assert.Equal(1, kq.TaiKhoanMoi);
        Assert.Equal(LoaiHocPhan.HocKyDoanhNghiep, kq.LoaiMon);

        var dangKys = await c.Db.DangKyMons.ToListAsync();
        Assert.Equal(2, dangKys.Count);
        Assert.All(dangKys, d =>
        {
            Assert.Equal(c.Dot.Id, d.MaDot);
            Assert.Equal(MaHocPhanHkdn, d.MaHocPhan);
            Assert.Equal(TrangThaiDangKyMon.DaDangKy, d.TrangThai);
        });

        var taiKhoanMoi = await c.Db.NguoiDungs
            .SingleAsync(n => n.Email == "sv002@sv.ute.udn.vn");
        Assert.Equal(VaiTro.SinhVien, taiKhoanMoi.VaiTro);
        Assert.False(taiKhoanMoi.PhaiDoiMatKhau);
        Assert.True(BCrypt.Net.BCrypt.Verify("Abc123456@", taiKhoanMoi.MatKhauHash));

        var hoSoMoi = await c.Db.SinhViens.SingleAsync(s => s.MaSoSinhVien == "SV002");
        Assert.Equal("20TCLC2", hoSoMoi.Lop);
        Assert.Equal(taiKhoanMoi.Id, hoSoMoi.MaNguoiDung);

        var lanImport = await c.Db.LanImports.SingleAsync();
        Assert.Equal("dang_ky_mon", lanImport.LoaiDuLieu);
        Assert.Equal(2, lanImport.ThanhCong);
        Assert.Equal(0, lanImport.ThatBai);
    }

    [Fact]
    public async Task Import_LanHaiCungHocPhan_BoQuaKhongNhanDoi()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        var request = Request(MaHocPhanHkdn, Dong(2, "SV001"));

        var lanDau = await service.ImportAsync(c.Dot.Id, request);
        var lanHai = await service.ImportAsync(c.Dot.Id, request);

        Assert.Equal(1, lanDau.ThanhCong);
        Assert.Equal(0, lanHai.ThanhCong);
        Assert.Equal(1, lanHai.BoQua);
        Assert.Single(lanHai.DaBoQua);
        Assert.Single(await c.Db.DangKyMons.ToListAsync());
    }

    [Fact]
    public async Task Import_ChuaCoTaiKhoanVaThieuHoTen_BaoLoiRiengDongDo()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);

        var kq = await service.ImportAsync(c.Dot.Id, Request(
            MaHocPhanHkdn,
            Dong(2, "SV002", hoTen: null),
            Dong(3, "SV001")));

        Assert.Equal(1, kq.ThatBai);
        Assert.Equal(1, kq.ThanhCong);
        Assert.Contains(kq.Loi, loi => loi.Contains("họ tên", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(await c.Db.NguoiDungs.ToListAsync(),
            n => n.Email == "sv002@sv.ute.udn.vn");
    }

    [Fact]
    public async Task Import_TatTuTaoTaiKhoan_KhongTaoTaiKhoanMoi()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        var request = Request(MaHocPhanHkdn, Dong(2, "SV002", "Sinh viên mới"));
        request.TaoTaiKhoanThieu = false;

        var kq = await service.ImportAsync(c.Dot.Id, request);

        Assert.Equal(1, kq.ThatBai);
        Assert.Contains(kq.Loi, loi => loi.Contains("tự tạo tài khoản", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(await c.Db.DangKyMons.ToListAsync());
    }

    [Fact]
    public async Task Import_DaDangKyHocPhanKhac_BaoLoiKhongGhiDe()
    {
        var c = await ChuanBiAsync();
        c.Db.DangKyMons.Add(new DangKyMon
        {
            MaDot = c.Dot.Id,
            MaSinhVien = c.SinhVien.Id,
            MaHocPhan = MaHocPhanTttn,
            TrangThai = TrangThaiDangKyMon.DaDangKy
        });
        await c.Db.SaveChangesAsync();

        var service = TaoService(c);
        var kq = await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));

        Assert.Equal(1, kq.ThatBai);
        Assert.Contains(kq.Loi, loi => loi.Contains("học phần khác", StringComparison.OrdinalIgnoreCase));

        var dangKy = await c.Db.DangKyMons.SingleAsync();
        Assert.Equal(MaHocPhanTttn, dangKy.MaHocPhan);
    }

    [Fact]
    public async Task Import_DangKyDaXoaMem_PhucHoiBanGhiCu()
    {
        var c = await ChuanBiAsync();
        var daXoa = new DangKyMon
        {
            MaDot = c.Dot.Id,
            MaSinhVien = c.SinhVien.Id,
            MaHocPhan = MaHocPhanTttn,
            TrangThai = TrangThaiDangKyMon.DaHuy,
            DaXoa = true
        };
        c.Db.DangKyMons.Add(daXoa);
        await c.Db.SaveChangesAsync();

        var service = TaoService(c);
        var kq = await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));

        Assert.Equal(1, kq.ThanhCong);

        var dangKy = await c.Db.DangKyMons.SingleAsync();
        Assert.Equal(daXoa.Id, dangKy.Id);
        Assert.False(dangKy.DaXoa);
        Assert.Equal(MaHocPhanHkdn, dangKy.MaHocPhan);
        Assert.Equal(TrangThaiDangKyMon.DaDangKy, dangKy.TrangThai);
    }

    [Fact]
    public async Task Import_DotDaKetThuc_TraConflict()
    {
        var c = await ChuanBiAsync(TrangThaiDotOjt.DaKetThuc);
        var service = TaoService(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001"))));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Import_KhongTimThayDotHoacHocPhan_TraNotFound()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);

        var exDot = await Assert.ThrowsAsync<AppException>(() =>
            service.ImportAsync("khong-ton-tai", Request(MaHocPhanHkdn, Dong(2, "SV001"))));
        Assert.Equal(404, exDot.StatusCode);

        var exHocPhan = await Assert.ThrowsAsync<AppException>(() =>
            service.ImportAsync(c.Dot.Id, Request("khong-ton-tai", Dong(2, "SV001"))));
        Assert.Equal(404, exHocPhan.StatusCode);
    }

    // -------------------------------------------------------------------
    // Danh sách / xoá / của tôi
    // -------------------------------------------------------------------

    [Fact]
    public async Task DanhSach_LocTheoHocPhanVaTuKhoa()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);

        await service.ImportAsync(c.Dot.Id, Request(
            MaHocPhanHkdn,
            Dong(2, "SV001"),
            Dong(3, "SV002", "Nguyễn Văn Mới", "20TCLC2")));
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanTttn, Dong(2, "SV003", "Trần Thị Ba")));

        var tatCa = await service.DanhSachAsync(c.Dot.Id, new DangKyMonQuery());
        Assert.Equal(3, tatCa.TotalItems);

        var hkdn = await service.DanhSachAsync(c.Dot.Id, new DangKyMonQuery
        {
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep
        });
        Assert.Equal(2, hkdn.TotalItems);
        Assert.All(hkdn.Items, d => Assert.Equal(LoaiHocPhan.HocKyDoanhNghiep, d.LoaiMon));

        var timKiem = await service.DanhSachAsync(c.Dot.Id, new DangKyMonQuery { TuKhoa = "nguyễn" });
        Assert.Single(timKiem.Items);
        Assert.Equal("SV002", timKiem.Items[0].MaSoSinhVien);
    }

    [Fact]
    public async Task DanhSach_SinhVienKhongDuocXem_ToanBo_TraForbidden()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.DanhSachAsync(c.Dot.Id, new DangKyMonQuery()));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Xoa_DangKy_XoaMemVaGhiAudit()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));

        var dangKy = await c.Db.DangKyMons.SingleAsync();
        await service.XoaAsync(c.Dot.Id, dangKy.Id);

        Assert.Empty(await c.Db.DangKyMons.ToListAsync());
        Assert.True(await c.Db.DangKyMons.IgnoreQueryFilters()
            .Select(d => d.DaXoa).SingleAsync());
    }

    [Fact]
    public async Task CuaToi_ChiTraDangKyCuaSinhVienDangNhap()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanTttn, Dong(2, "SV002", "Sinh viên khác")));

        var cuaToi = new DangKyMonService(
            c.Db,
            new FakeCurrentUser { VaiTro = VaiTro.SinhVien, MaSinhVien = c.SinhVien.Id },
            new FakeAuditLogger(),
            TestSupport.TaoConfig(),
            new FakeThongBaoNotifier());

        var danhSach = await cuaToi.CuaToiAsync();

        var dk = Assert.Single(danhSach);
        Assert.Equal("Học kỳ doanh nghiệp", dk.TenHocPhan);
        Assert.Equal(LoaiHocPhan.HocKyDoanhNghiep, dk.LoaiMon);
        Assert.Equal(c.Dot.Id, dk.MaDot);
        Assert.Equal("HK1", dk.HocKy);
        Assert.Equal("2026-2027", dk.NamHoc);
    }

    [Fact]
    public async Task CuaToi_KhongPhaiSinhVien_TraForbidden()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CuaToiAsync());

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task HocPhan_LocTheoLoaiVaDemSoDangKy()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));

        var tatCa = await service.DanhSachHocPhanAsync(null);
        Assert.Equal(2, tatCa.Count);

        var tttn = await service.DanhSachHocPhanAsync(LoaiHocPhan.ThucTapTotNghiep);
        var hocPhan = Assert.Single(tttn);
        Assert.Equal(MaHocPhanTttn, hocPhan.MaHocPhan);
        Assert.Equal(0, hocPhan.SoSinhVienDangKy);

        var hkdn = Assert.Single(await service.DanhSachHocPhanAsync(LoaiHocPhan.HocKyDoanhNghiep));
        Assert.Equal(1, hkdn.SoSinhVienDangKy);
    }

    [Fact]
    public async Task DotOjt_TraVeSoLuongDangKyTheoTungLoaiMon()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c);
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanHkdn, Dong(2, "SV001")));
        await service.ImportAsync(c.Dot.Id, Request(MaHocPhanTttn, Dong(2, "SV002", "Sinh viên TTTN")));

        var dotService = new DotOjtService(c.Db, GiaoVu(), new FakeAuditLogger());
        var dot = await dotService.ChiTietAsync(c.Dot.Id);

        Assert.Equal(1, dot.SoDangKyHocKyDoanhNghiep);
        Assert.Equal(1, dot.SoDangKyThucTapTotNghiep);
    }
}
