using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Ojt.Infrastructure.Recruitment;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Kiểm thử Đợt 2B: nhóm SV có việc, random chốt danh sách, xin thêm slot, random GVHD, đơn SV, chặn hủy hồ sơ random.</summary>
public class PhanCongDonSv2BTests
{
    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt Dot { get; init; }
        public required HocPhan HocPhan { get; init; }
        public required DoanhNghiep Dn1 { get; init; }
        public required DoanhNghiep Dn2 { get; init; }
        public required NguoiDung HrDn1 { get; init; }
        public required NguoiDung MentorDn1 { get; init; }
        public required GiangVien Gv1 { get; init; }
        public required GiangVien Gv2 { get; init; }
        public required FakeAuditLogger Audit { get; init; }
        public required FakeThongBaoNotifier Notifier { get; init; }
        public required FakeEmailSender Email { get; init; }
    }

    private static NguoiDung TaoNguoiDung(string hoTen, string email, string vaiTro) => new()
    {
        HoTen = hoTen,
        Email = email,
        VaiTro = vaiTro,
        TrangThai = TrangThaiNguoiDung.HoatDong
    };

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var dot = new DotOjt
        {
            TenDot = "Đợt 2B",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            NgayBatDauThucTap = new DateOnly(2026, 9, 5),
            NgayKetThucThucTap = new DateOnly(2026, 12, 20),
            TrangThai = TrangThaiDotOjt.DangDienRa
        };
        db.DotOjts.Add(dot);

        var hocPhan = new HocPhan
        {
            TenHocPhan = "Học kỳ doanh nghiệp",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            KhoaApDung = "CNTT",
            SoTinChi = 3
        };
        db.HocPhans.Add(hocPhan);

        var dn1 = new DoanhNghiep { TenDoanhNghiep = "Công ty 1", MaSoThue = "0311111111", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        var dn2 = new DoanhNghiep { TenDoanhNghiep = "Công ty 2", MaSoThue = "0322222222", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        db.DoanhNghieps.AddRange(dn1, dn2);

        var hrDn1 = TaoNguoiDung("HR Một", "hr1@dn.vn", VaiTro.NhanVienDN);
        var mentorDn1 = TaoNguoiDung("Mentor Một", "mentor1@dn.vn", VaiTro.NhanVienDN);
        var gv1User = TaoNguoiDung("GV Một", "gv1@gv.ute.udn.vn", VaiTro.GiangVien);
        var gv2User = TaoNguoiDung("GV Hai", "gv2@gv.ute.udn.vn", VaiTro.GiangVien);
        db.NguoiDungs.AddRange(hrDn1, mentorDn1, gv1User, gv2User);
        await db.SaveChangesAsync();

        db.NhanVienDns.AddRange(
            new NhanVienDn { MaDoanhNghiep = dn1.Id, MaNguoiDung = hrDn1.Id, VaiTroNoiBo = VaiTroNoiBo.Hr },
            new NhanVienDn { MaDoanhNghiep = dn1.Id, MaNguoiDung = mentorDn1.Id, VaiTroNoiBo = VaiTroNoiBo.Mentor });

        var gv1 = new GiangVien { MaNguoiDung = gv1User.Id, MaSoGiangVien = "GV001", SoSinhVienToiDa = 15 };
        var gv2 = new GiangVien { MaNguoiDung = gv2User.Id, MaSoGiangVien = "GV002", SoSinhVienToiDa = 15 };
        db.GiangViens.AddRange(gv1, gv2);
        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            Dot = dot,
            HocPhan = hocPhan,
            Dn1 = dn1,
            Dn2 = dn2,
            HrDn1 = hrDn1,
            MentorDn1 = mentorDn1,
            Gv1 = gv1,
            Gv2 = gv2,
            Audit = new FakeAuditLogger(),
            Notifier = new FakeThongBaoNotifier(),
            Email = new FakeEmailSender()
        };
    }

    private static FakeCurrentUser TruongBoMon() => new() { VaiTro = VaiTro.TrungBoMon };
    private static FakeCurrentUser GiaoVu() => new() { VaiTro = VaiTro.GiaoVu };

    private static PhanCongService TaoPhanCong(BoiCanh c, ICurrentUser user)
        => new(c.Db, user, c.Audit, c.Notifier);

    private static DonSvService TaoDonSv(BoiCanh c, ICurrentUser user)
        => new(c.Db, user, c.Audit, c.Notifier);

    private static UngTuyenService TaoUngTuyen(BoiCanh c, ICurrentUser user)
        => new(c.Db, user, c.Audit, c.Email, c.Notifier);

    private static async Task<SinhVien> ThemSinhVienAsync(
        BoiCanh c, string mssv, bool dangKy = true, bool coCv = true)
    {
        var nguoiDung = TaoNguoiDung("SV " + mssv, mssv.ToLowerInvariant() + "@sv.ute.udn.vn", VaiTro.SinhVien);
        c.Db.NguoiDungs.Add(nguoiDung);
        await c.Db.SaveChangesAsync();

        var sv = new SinhVien { MaNguoiDung = nguoiDung.Id, MaSoSinhVien = mssv, Lop = "20TCLC1" };
        c.Db.SinhViens.Add(sv);
        await c.Db.SaveChangesAsync();

        if (dangKy)
        {
            c.Db.DangKyMons.Add(new DangKyMon
            {
                MaDot = c.Dot.Id,
                MaSinhVien = sv.Id,
                MaHocPhan = c.HocPhan.Id,
                TrangThai = TrangThaiDangKyMon.DaDangKy
            });
            await c.Db.SaveChangesAsync();
        }

        if (coCv)
        {
            c.Db.HoSoCaNhans.Add(new HoSoCaNhan { MaSinhVien = sv.Id, TieuDe = "CV " + mssv });
            await c.Db.SaveChangesAsync();
        }

        return sv;
    }

    private static FakeCurrentUser NguoiDungSinhVien(SinhVien sv) => new()
    {
        MaNguoiDung = sv.MaNguoiDung,
        VaiTro = VaiTro.SinhVien
    };

    private static async Task<BaiTuyenDung> ThemBaiAsync(
        BoiCanh c, DoanhNghiep dn, string tenViTri, int conLai,
        bool canPhongVan = false, string trangThaiTuyen = TrangThaiTuyen.DangTuyen)
    {
        var bai = new BaiTuyenDung
        {
            MaDot = c.Dot.Id,
            MaDoanhNghiep = dn.Id,
            TenViTri = tenViTri,
            SoLuong = conLai,
            SoLuongConLai = conLai,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = trangThaiTuyen,
            CanPhongVan = canPhongVan
        };
        c.Db.BaiTuyenDungs.Add(bai);
        await c.Db.SaveChangesAsync();
        return bai;
    }

    private static async Task<PhienOjt> ThemPhienAsync(
        BoiCanh c, SinhVien sv, DoanhNghiep dn, bool chinh, string trangThaiPhien, string? maGv = null)
    {
        var phien = new PhienOjt
        {
            MaDot = c.Dot.Id,
            MaSinhVien = sv.Id,
            MaDoanhNghiep = dn.Id,
            MaGiangVien = maGv,
            TrangThai = trangThaiPhien,
            LaPhienChinh = chinh
        };
        c.Db.PhienOjts.Add(phien);
        await c.Db.SaveChangesAsync();
        return phien;
    }

    // -------------------------------------------------------------------
    // Nhóm SV có việc + điều kiện tin random
    // -------------------------------------------------------------------
    [Fact]
    public async Task SinhVienCuaDot_PhanNhomDung()
    {
        var c = await ChuanBiAsync();
        var svPhien = await ThemSinhVienAsync(c, "SV001");
        await ThemPhienAsync(c, svPhien, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap);

        var svHoSo = await ThemSinhVienAsync(c, "SV002");
        var bai = await ThemBaiAsync(c, c.Dn1, "Vị trí A", 2);
        c.Db.HoSoUngTuyens.Add(new HoSoUngTuyen
        {
            MaSinhVien = svHoSo.Id,
            MaBai = bai.Id,
            TrangThai = TrangThaiHoSoUngTuyen.TiepNhan
        });

        var svToTrinh = await ThemSinhVienAsync(c, "SV003");
        c.Db.ToTrinhDoanhNghiepNgoais.Add(new ToTrinhDoanhNghiepNgoai
        {
            MaSinhVien = svToTrinh.Id,
            MaDot = c.Dot.Id,
            TenDoanhNghiep = "Công ty Ngoài",
            TrangThaiDuyet = TrangThaiDuyetToTrinh.DaDuyet
        });

        var svDangXuLy = await ThemSinhVienAsync(c, "SV004");
        c.Db.HoSoUngTuyens.Add(new HoSoUngTuyen
        {
            MaSinhVien = svDangXuLy.Id,
            MaBai = bai.Id,
            TrangThai = TrangThaiHoSoUngTuyen.ChoDuyet
        });

        var svChua = await ThemSinhVienAsync(c, "SV005");
        await c.Db.SaveChangesAsync();

        var kq = await TaoPhanCong(c, TruongBoMon()).SinhVienCuaDotAsync(c.Dot.Id);

        Assert.Contains(kq.DaCoViec, s => s.MaSinhVien == svPhien.Id);
        Assert.Contains(kq.DaCoViec, s => s.MaSinhVien == svHoSo.Id);
        Assert.Contains(kq.DaCoViec, s => s.MaSinhVien == svToTrinh.Id);
        Assert.Contains(kq.DangXuLy, s => s.MaSinhVien == svDangXuLy.Id);
        Assert.Contains(kq.ChuaCoViec, s => s.MaSinhVien == svChua.Id);
    }

    [Fact]
    public async Task RandomPreview_ChiSVChuaCoViecVaTinKhongPhongVanConSlot()
    {
        var c = await ChuanBiAsync();
        var svDaCoViec = await ThemSinhVienAsync(c, "SV001");
        await ThemPhienAsync(c, svDaCoViec, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap);
        var sv1 = await ThemSinhVienAsync(c, "SV002");
        var sv2 = await ThemSinhVienAsync(c, "SV003");

        var tinHopLe = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 1);
        var tinCoPv = await ThemBaiAsync(c, c.Dn1, "Tin có PV", 5, canPhongVan: true);
        var tinHetSlot = await ThemBaiAsync(c, c.Dn1, "Tin hết slot", 0);
        var dnNgung = new DoanhNghiep { TenDoanhNghiep = "Công ty Ngừng", MaSoThue = "0399999998", TrangThai = TrangThaiDoanhNghiep.NgungHopTac };
        c.Db.DoanhNghieps.Add(dnNgung);
        await c.Db.SaveChangesAsync();
        await ThemBaiAsync(c, dnNgung, "Tin DN ngừng", 5);

        var preview = await TaoPhanCong(c, TruongBoMon()).RandomPreviewAsync(c.Dot.Id, new RandomPreviewRequest());

        var gan = Assert.Single(preview.Assignments);
        Assert.Equal(tinHopLe.Id, gan.MaBai);
        Assert.Contains(new[] { sv1.Id, sv2.Id }, id => id == gan.MaSinhVien);
        Assert.Single(preview.ChuaPhanDuoc);
        Assert.DoesNotContain(preview.Assignments, a => a.MaBai == tinCoPv.Id || a.MaBai == tinHetSlot.Id);
        Assert.Empty(await c.Db.HoSoUngTuyens.ToListAsync());
    }

    [Fact]
    public async Task Random_BaiCuaDotKhac_VanDuocChonVaXacNhan()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV007");

        var dotKhac = new DotOjt
        {
            TenDot = "Đợt phát hành khác",
            HocKy = "HK2",
            NamHoc = "2027-2028",
            NgayBatDau = new DateOnly(2027, 1, 1),
            NgayKetThuc = new DateOnly(2027, 5, 31),
            TrangThai = TrangThaiDotOjt.ChuanBi
        };
        c.Db.DotOjts.Add(dotKhac);
        await c.Db.SaveChangesAsync();

        var baiDotKhac = new BaiTuyenDung
        {
            MaDot = dotKhac.Id,
            MaDoanhNghiep = c.Dn1.Id,
            TenViTri = "Tin đợt khác",
            SoLuong = 5,
            SoLuongConLai = 5,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen,
            CanPhongVan = false
        };
        c.Db.BaiTuyenDungs.Add(baiDotKhac);
        await c.Db.SaveChangesAsync();

        var tinRandom = await TaoPhanCong(c, TruongBoMon()).TinRandomAsync(c.Dot.Id);
        var tin = Assert.Single(tinRandom.DuDieuKien);
        Assert.Equal(dotKhac.TenDot, tin.TenDot);

        var preview = await TaoPhanCong(c, TruongBoMon()).RandomPreviewAsync(c.Dot.Id, new RandomPreviewRequest());
        var gan = Assert.Single(preview.Assignments);
        Assert.Equal(baiDotKhac.Id, gan.MaBai);
        Assert.Equal(sv.Id, gan.MaSinhVien);

        var kq = await TaoPhanCong(c, TruongBoMon()).RandomConfirmAsync(c.Dot.Id, new RandomConfirmRequest
        {
            Assignments = preview.Assignments.Select(a => new RandomConfirmItem { MaSinhVien = a.MaSinhVien, MaBai = a.MaBai }).ToList()
        });
        Assert.Equal(1, kq.DaTao);
        Assert.Empty(kq.ThatBai);
    }

    [Fact]
    public async Task RandomConfirm_TaoHoSoTiepNhan_TruSlot_DongTinKhiVeKhong_ThongBao()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 1);
        bai.MaHrPhuTrach = (await c.Db.NhanVienDns.FirstAsync(n => n.MaNguoiDung == c.HrDn1.Id)).Id;
        await c.Db.SaveChangesAsync();

        var kq = await TaoPhanCong(c, TruongBoMon()).RandomConfirmAsync(c.Dot.Id,
            new RandomConfirmRequest
            {
                Assignments = new List<RandomConfirmItem>
                {
                    new() { MaSinhVien = sv.Id, MaBai = bai.Id }
                }
            });

        Assert.Equal(1, kq.DaTao);
        Assert.Empty(kq.ThatBai);

        var hoSo = await c.Db.HoSoUngTuyens.SingleAsync();
        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, hoSo.TrangThai);
        Assert.Equal(NguonTiepNhan.RandomChotDanhSach, hoSo.NguonTiepNhan);
        Assert.NotNull(hoSo.MaHoSoCaNhan);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(0, baiSau.SoLuongConLai);
        Assert.Equal(TrangThaiTuyen.DaDong, baiSau.TrangThaiTuyen);

        Assert.Contains(c.Notifier.DaGui, x => x.MaNguoiDung == sv.MaNguoiDung);
    }

    [Fact]
    public async Task RandomConfirm_CapSvDaCoViecGiuaChung_VaoThatBaiKhongTaoTrung()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 2);

        var preview = await TaoPhanCong(c, TruongBoMon()).RandomPreviewAsync(c.Dot.Id, new RandomPreviewRequest());
        Assert.Single(preview.Assignments);

        // Giữa chừng SV đã có phiên chính.
        await ThemPhienAsync(c, sv, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap);

        var kq = await TaoPhanCong(c, TruongBoMon()).RandomConfirmAsync(c.Dot.Id,
            new RandomConfirmRequest
            {
                Assignments = preview.Assignments
                    .Select(a => new RandomConfirmItem { MaSinhVien = a.MaSinhVien, MaBai = a.MaBai })
                    .ToList()
            });

        Assert.Equal(0, kq.DaTao);
        Assert.Single(kq.ThatBai);
        Assert.Empty(await c.Db.HoSoUngTuyens.ToListAsync());
    }

    [Fact]
    public async Task RandomConfirm_SvChuaCoCv_VaoThatBai()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001", coCv: false);
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 1);

        var kq = await TaoPhanCong(c, TruongBoMon()).RandomConfirmAsync(c.Dot.Id,
            new RandomConfirmRequest
            {
                Assignments = new List<RandomConfirmItem>
                {
                    new() { MaSinhVien = sv.Id, MaBai = bai.Id }
                }
            });

        Assert.Equal(0, kq.DaTao);
        Assert.Contains(kq.ThatBai, t => t.LyDo.Contains("chưa có CV"));
        Assert.Empty(await c.Db.HoSoUngTuyens.ToListAsync());
    }

    // -------------------------------------------------------------------
    // Chặn hủy/từ chối hồ sơ random
    // -------------------------------------------------------------------
    private static async Task<HoSoUngTuyen> TaoHoSoRandomAsync(BoiCanh c, SinhVien sv, BaiTuyenDung bai)
    {
        var hoSo = new HoSoUngTuyen
        {
            MaSinhVien = sv.Id,
            MaBai = bai.Id,
            TrangThai = TrangThaiHoSoUngTuyen.TiepNhan,
            NguonTiepNhan = NguonTiepNhan.RandomChotDanhSach,
            NgayNop = DateTime.UtcNow
        };
        c.Db.HoSoUngTuyens.Add(hoSo);
        await c.Db.SaveChangesAsync();
        return hoSo;
    }

    [Fact]
    public async Task HuyHoSoRandom_SinhVien_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 2);
        var hoSo = await TaoHoSoRandomAsync(c, sv, bai);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoUngTuyen(c, NguoiDungSinhVien(sv)).HuyAsync(hoSo.Id));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("phân công bắt buộc", ex.Message);
    }

    [Fact]
    public async Task DnTuChoiHoSoRandom_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin không PV", 2);
        var hoSo = await TaoHoSoRandomAsync(c, sv, bai);

        var hr = new FakeCurrentUser { MaNguoiDung = c.HrDn1.Id, VaiTro = VaiTro.NhanVienDN };
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoUngTuyen(c, hr).KetQuaPhongVanAsync(hoSo.Id,
                new KetQuaPhongVanRequest { TiepNhan = false, LyDoTuChoi = "Không phù hợp" }));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("phân công bắt buộc", ex.Message);
    }

    // -------------------------------------------------------------------
    // Xin mở thêm slot
    // -------------------------------------------------------------------
    [Fact]
    public async Task XinThemSlot_ChoPhanHoiGuiTiep_Tra409_HrDongY_MoLaiTinDaDong()
    {
        var c = await ChuanBiAsync();
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin đã đóng", 0,
            trangThaiTuyen: TrangThaiTuyen.DaDong);

        var yeuCau = await TaoPhanCong(c, TruongBoMon()).GuiYeuCauThemSlotAsync(bai.Id,
            new TaoYeuCauThemSlotRequest { SoLuongCanThem = 2 });

        var exGuiTiep = await Assert.ThrowsAsync<AppException>(() =>
            TaoPhanCong(c, TruongBoMon()).GuiYeuCauThemSlotAsync(bai.Id,
                new TaoYeuCauThemSlotRequest { SoLuongCanThem = 1 }));
        Assert.Equal(409, exGuiTiep.StatusCode);

        var hr = new FakeCurrentUser { MaNguoiDung = c.HrDn1.Id, VaiTro = VaiTro.NhanVienDN };
        var kq = await TaoPhanCong(c, hr).PhanHoiYeuCauAsync(bai.Id, yeuCau.MaYeuCau,
            new PhanHoiYeuCauRequest { ChapNhan = true, SoLuongThem = 3 });

        Assert.Equal(TrangThaiYeuCauThemSlot.DaChapNhan, kq.TrangThai);
        Assert.Equal(3, kq.SoLuongThemThucTe);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(3, baiSau.SoLuong);
        Assert.Equal(3, baiSau.SoLuongConLai);
        Assert.Equal(TrangThaiTuyen.DangTuyen, baiSau.TrangThaiTuyen);
    }

    [Fact]
    public async Task PhanHoiYeuCau_TuChoiThieuLyDo_Tra422_MentorThuan_403_DnKhac_404()
    {
        var c = await ChuanBiAsync();
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin A", 1);
        var yeuCau = await TaoPhanCong(c, TruongBoMon()).GuiYeuCauThemSlotAsync(bai.Id,
            new TaoYeuCauThemSlotRequest { SoLuongCanThem = 1 });

        var hr = new FakeCurrentUser { MaNguoiDung = c.HrDn1.Id, VaiTro = VaiTro.NhanVienDN };
        var ex422 = await Assert.ThrowsAsync<AppException>(() =>
            TaoPhanCong(c, hr).PhanHoiYeuCauAsync(bai.Id, yeuCau.MaYeuCau,
                new PhanHoiYeuCauRequest { ChapNhan = false }));
        Assert.Equal(422, ex422.StatusCode);

        var mentor = new FakeCurrentUser { MaNguoiDung = c.MentorDn1.Id, VaiTro = VaiTro.NhanVienDN };
        var ex403 = await Assert.ThrowsAsync<AppException>(() =>
            TaoPhanCong(c, mentor).PhanHoiYeuCauAsync(bai.Id, yeuCau.MaYeuCau,
                new PhanHoiYeuCauRequest { ChapNhan = true, SoLuongThem = 1 }));
        Assert.Equal(403, ex403.StatusCode);

        // HR thuộc DN khác → 404.
        var hrDn2User = TaoNguoiDung("HR Hai", "hr2@dn.vn", VaiTro.NhanVienDN);
        c.Db.NguoiDungs.Add(hrDn2User);
        await c.Db.SaveChangesAsync();
        c.Db.NhanVienDns.Add(new NhanVienDn
        {
            MaDoanhNghiep = c.Dn2.Id,
            MaNguoiDung = hrDn2User.Id,
            VaiTroNoiBo = VaiTroNoiBo.Hr
        });
        await c.Db.SaveChangesAsync();

        var hrDnKhac = new FakeCurrentUser { MaNguoiDung = hrDn2User.Id, VaiTro = VaiTro.NhanVienDN };
        var ex404 = await Assert.ThrowsAsync<AppException>(() =>
            TaoPhanCong(c, hrDnKhac).PhanHoiYeuCauAsync(bai.Id, yeuCau.MaYeuCau,
                new PhanHoiYeuCauRequest { ChapNhan = true, SoLuongThem = 1 }));
        Assert.Equal(404, ex404.StatusCode);
    }

    // -------------------------------------------------------------------
    // Random GVHD
    // -------------------------------------------------------------------
    [Fact]
    public async Task RandomGvhd_KhongVuotMax_PhiEnThuaVaoChuaPhanDuoc_ConfirmGanDung()
    {
        var c = await ChuanBiAsync();
        c.Gv1.SoSinhVienToiDa = 1;
        c.Gv2.SoSinhVienToiDa = 2;
        await c.Db.SaveChangesAsync();

        // GV1 đã đủ tải (1 phiên chính DangThucTap).
        var svTam = await ThemSinhVienAsync(c, "SV900");
        await ThemPhienAsync(c, svTam, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap, maGv: c.Gv1.Id);

        var cacSv = new List<SinhVien>();
        for (var i = 1; i <= 3; i++)
        {
            var sv = await ThemSinhVienAsync(c, "SVG" + i);
            cacSv.Add(sv);
            await ThemPhienAsync(c, sv, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap);
        }

        var service = TaoPhanCong(c, TruongBoMon());
        var preview = await service.RandomGvhdPreviewAsync(c.Dot.Id);

        Assert.All(preview.Assignments, a => Assert.Equal(c.Gv2.Id, a.MaGiangVien));
        Assert.Equal(2, preview.Assignments.Count);
        Assert.Single(preview.ChuaPhanDuoc);

        var kq = await service.RandomGvhdConfirmAsync(c.Dot.Id,
            new GvhdConfirmRequest
            {
                Assignments = preview.Assignments
                    .Select(a => new GanGvhdConfirmItem { MaPhien = a.MaPhien, MaGiangVien = a.MaGiangVien })
                    .ToList()
            });

        Assert.Equal(2, kq.DaGan);
        var phienDaGan = await c.Db.PhienOjts.AsNoTracking()
            .Where(p => p.MaGiangVien == c.Gv2.Id && p.LaPhienChinh)
            .ToListAsync();
        Assert.Equal(2, phienDaGan.Count);
    }

    // -------------------------------------------------------------------
    // Đơn SV
    // -------------------------------------------------------------------
    private static FakeCurrentUser NguoiDungCua(SinhVien sv) => NguoiDungSinhVien(sv);

    [Fact]
    public async Task DonSv_TaoTrungPending_CungLoai_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn2, "Tin đích", 2);

        var don = await TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
        {
            MaDot = c.Dot.Id,
            LoaiDon = LoaiDonSv.LamThemDNThu2,
            MaBaiDnMoi = bai.Id,
            LyDo = "Muốn làm thêm"
        });
        Assert.Equal(TrangThaiDonSv.ChoDuyet, don.TrangThai);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
            {
                MaDot = c.Dot.Id,
                LoaiDon = LoaiDonSv.LamThemDNThu2,
                MaBaiDnMoi = bai.Id,
                LyDo = "Gửi lại"
            }));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DonSv_DuyetLamThem_TaoPhienPhuVaTruSlot_DuyetLanHai_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        await ThemPhienAsync(c, sv, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap, maGv: c.Gv1.Id);
        var bai = await ThemBaiAsync(c, c.Dn2, "Tin DN2", 1);

        var don = await TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
        {
            MaDot = c.Dot.Id,
            LoaiDon = LoaiDonSv.LamThemDNThu2,
            MaBaiDnMoi = bai.Id,
            LyDo = "Làm thêm cuối tuần"
        });

        var kq = await TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon);
        Assert.Equal(TrangThaiDonSv.DaDuyet, kq.TrangThai);

        var phienPhu = await c.Db.PhienOjts.AsNoTracking()
            .FirstAsync(p => p.MaSinhVien == sv.Id && !p.LaPhienChinh);
        Assert.Equal(don.MaDon, phienPhu.MaDonSv);
        Assert.Equal(c.Dn2.Id, phienPhu.MaDoanhNghiep);
        Assert.Equal(c.Gv1.Id, phienPhu.MaGiangVien);

        var hoSo = await c.Db.HoSoUngTuyens.SingleAsync(h => h.MaBai == bai.Id);
        Assert.Equal(NguonTiepNhan.DonLamThem, hoSo.NguonTiepNhan);
        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, hoSo.TrangThai);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(0, baiSau.SoLuongConLai);
        Assert.Equal(TrangThaiTuyen.DaDong, baiSau.TrangThaiTuyen);

        var ex2 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon));
        Assert.Equal(409, ex2.StatusCode);
    }

    [Fact]
    public async Task DonSv_DuyetDoiCho_ChinhCuRut_PhiensChinhMoi_HoSoCuTuChoi()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var phienCu = await ThemPhienAsync(c, sv, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap, maGv: c.Gv1.Id);

        var baiCu = await ThemBaiAsync(c, c.Dn1, "Tin cũ", 2);
        var hoSoCu = new HoSoUngTuyen
        {
            MaSinhVien = sv.Id,
            MaBai = baiCu.Id,
            TrangThai = TrangThaiHoSoUngTuyen.TiepNhan,
            NguonTiepNhan = NguonTiepNhan.RandomChotDanhSach
        };
        c.Db.HoSoUngTuyens.Add(hoSoCu);
        await c.Db.SaveChangesAsync();

        var baiMoi = await ThemBaiAsync(c, c.Dn2, "Tin đích", 2);
        var don = await TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
        {
            MaDot = c.Dot.Id,
            LoaiDon = LoaiDonSv.DoiCho,
            MaBaiDnMoi = baiMoi.Id,
            LyDo = "Doanh nghiệp cũ không còn mentor"
        });

        await TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon);

        var phienCuSau = await c.Db.PhienOjts.AsNoTracking().FirstAsync(p => p.Id == phienCu.Id);
        Assert.Equal(TrangThaiPhienOjt.Rut, phienCuSau.TrangThai);
        Assert.False(phienCuSau.LaPhienChinh);
        Assert.Contains("mentor", phienCuSau.LyDoNghi ?? string.Empty);

        var phienMoi = await c.Db.PhienOjts.AsNoTracking()
            .FirstAsync(p => p.MaSinhVien == sv.Id && p.LaPhienChinh);
        Assert.Equal(c.Dn2.Id, phienMoi.MaDoanhNghiep);
        Assert.Equal(don.MaDon, phienMoi.MaDonSv);
        Assert.Equal(c.Gv1.Id, phienMoi.MaGiangVien);

        var hoSoCuSau = await c.Db.HoSoUngTuyens.AsNoTracking().FirstAsync(h => h.Id == hoSoCu.Id);
        Assert.Equal(TrangThaiHoSoUngTuyen.TuChoi, hoSoCuSau.TrangThai);

        var hoSoMoi = await c.Db.HoSoUngTuyens.AsNoTracking()
            .FirstAsync(h => h.MaBai == baiMoi.Id);
        Assert.Equal(NguonTiepNhan.DonDoiCho, hoSoMoi.NguonTiepNhan);
        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, hoSoMoi.TrangThai);
    }

    [Fact]
    public async Task DonSv_DuyetDoiCho_HoanSlotTinCuDungMotLan()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");

        var baiCu = await ThemBaiAsync(c, c.Dn1, "Tin cũ đã đầy", 0, trangThaiTuyen: TrangThaiTuyen.DaDong);
        baiCu.SoLuong = 1;
        await c.Db.SaveChangesAsync();
        var hoSoCu = new HoSoUngTuyen
        {
            MaSinhVien = sv.Id,
            MaBai = baiCu.Id,
            TrangThai = TrangThaiHoSoUngTuyen.TiepNhan,
            NguonTiepNhan = NguonTiepNhan.RandomChotDanhSach
        };
        c.Db.HoSoUngTuyens.Add(hoSoCu);
        await c.Db.SaveChangesAsync();

        var phienCu = await ThemPhienAsync(c, sv, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap, maGv: c.Gv1.Id);
        phienCu.MaHoSoUngTuyen = hoSoCu.Id;
        await c.Db.SaveChangesAsync();

        var baiMoi = await ThemBaiAsync(c, c.Dn2, "Tin đích", 2);
        var don = await TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
        {
            MaDot = c.Dot.Id,
            LoaiDon = LoaiDonSv.DoiCho,
            MaBaiDnMoi = baiMoi.Id,
            LyDo = "Đổi chỗ"
        });

        await TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon);

        var baiCuSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == baiCu.Id);
        Assert.Equal(1, baiCuSau.SoLuongConLai);
        Assert.Equal(TrangThaiTuyen.DangTuyen, baiCuSau.TrangThaiTuyen);
        Assert.Equal(1, baiCuSau.PhienBan);

        // Duyệt lần 2 -> 409 và KHÔNG hoàn trùng lần nữa.
        var ex2 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon));
        Assert.Equal(409, ex2.StatusCode);
        var baiCuSau2 = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == baiCu.Id);
        Assert.Equal(1, baiCuSau2.SoLuongConLai);
    }

    [Fact]
    public async Task NopLaiSauKhiHuy_KhoiPhucHoSo_TrungKhiChuaHuy_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var bai = await ThemBaiAsync(c, c.Dn1, "Tin tuyển", 2);
        var cv = await c.Db.HoSoCaNhans.AsNoTracking().FirstAsync(h => h.MaSinhVien == sv.Id);
        var ungTuyen = TaoUngTuyen(c, NguoiDungSinhVien(sv));

        var lanDau = await ungTuyen.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        });

        var exTrung = await Assert.ThrowsAsync<AppException>(() =>
            ungTuyen.NopHoSoAsync(new NopHoSoRequest { MaBai = bai.Id, MaHoSoCaNhan = cv.Id }));
        Assert.Equal(409, exTrung.StatusCode);

        await ungTuyen.HuyAsync(lanDau.MaHoSo);

        var lanHai = await ungTuyen.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        });

        Assert.Equal(lanDau.MaHoSo, lanHai.MaHoSo);
        Assert.Equal(TrangThaiHoSoUngTuyen.ChoDuyet, lanHai.TrangThai);
        Assert.Equal(NguonTiepNhan.Thuong, lanHai.NguonTiepNhan);
        Assert.Single(await c.Db.HoSoUngTuyens.IgnoreQueryFilters()
            .Where(h => h.MaSinhVien == sv.Id && h.MaBai == bai.Id)
            .ToListAsync());
        Assert.False((await c.Db.HoSoUngTuyens.IgnoreQueryFilters()
            .SingleAsync(h => h.Id == lanDau.MaHoSo)).DaXoa);
    }

    [Fact]
    public async Task RandomGvhd_PreviewKhongLayPhienPhu()
    {
        var c = await ChuanBiAsync();
        var sv1 = await ThemSinhVienAsync(c, "SV001");
        var sv2 = await ThemSinhVienAsync(c, "SV002");
        var phienChinh = await ThemPhienAsync(c, sv1, c.Dn1, chinh: true, TrangThaiPhienOjt.DangThucTap);
        var phienPhu = await ThemPhienAsync(c, sv2, c.Dn1, chinh: false, TrangThaiPhienOjt.DangThucTap);

        var preview = await TaoPhanCong(c, TruongBoMon()).RandomGvhdPreviewAsync(c.Dot.Id);

        Assert.Contains(preview.Assignments, a => a.MaPhien == phienChinh.Id);
        Assert.DoesNotContain(preview.Assignments, a => a.MaPhien == phienPhu.Id);
        Assert.DoesNotContain(preview.ChuaPhanDuoc, a => a.MaPhien == phienPhu.Id);
    }

    [Fact]
    public async Task DonSv_TinDichHetSlot_Duyet_Tra422_VaSvXemDonNguoiKhac_404()
    {
        var c = await ChuanBiAsync();
        var sv = await ThemSinhVienAsync(c, "SV001");
        var svKhac = await ThemSinhVienAsync(c, "SV002");
        var baiHetSlot = await ThemBaiAsync(c, c.Dn2, "Tin hết slot", 0);

        var don = await TaoDonSv(c, NguoiDungCua(sv)).TaoAsync(new TaoDonSvRequest
        {
            MaDot = c.Dot.Id,
            LoaiDon = LoaiDonSv.LamThemDNThu2,
            MaBaiDnMoi = baiHetSlot.Id,
            LyDo = "Muốn làm thêm"
        });

        var ex422 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDonSv(c, TruongBoMon()).DuyetAsync(don.MaDon));
        Assert.Equal(422, ex422.StatusCode);
        Assert.Contains("hết chỉ tiêu", ex422.Message);

        var ex404 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDonSv(c, NguoiDungCua(svKhac)).ChiTietAsync(don.MaDon));
        Assert.Equal(404, ex404.StatusCode);
    }
}
