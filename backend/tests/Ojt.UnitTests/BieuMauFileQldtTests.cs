using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Notifications.Dtos;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Ojt.Infrastructure.Notifications;
using Ojt.Infrastructure.Recruitment;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Biá»ƒu máº«u file tháº­t + má»¥c biá»ƒu máº«u, import QLDT (ngÃ y hiá»‡u lá»±c), thÃ´ng bÃ¡o lá»‹ch bÃ¡o cÃ¡o, nháº¯c háº¡n 7/1 ngÃ y.</summary>
public class BieuMauFileQldtTests
{
    private static FakeCurrentUser GiaoVu(string? maNguoiDung = null) => new()
    {
        MaNguoiDung = maNguoiDung ?? Guid.NewGuid().ToString(),
        VaiTro = VaiTro.GiaoVu
    };

    private static FakeCurrentUser TruongBoMon(string? maNguoiDung = null) => new()
    {
        MaNguoiDung = maNguoiDung ?? Guid.NewGuid().ToString(),
        VaiTro = VaiTro.TrungBoMon
    };

    private static BieuMauService BieuMauSvc(AppDbContext db, ICurrentUser nguoiDung)
        => new(db, nguoiDung, new FakeAuditLogger());

    private static byte[] FileDocxMau() => new byte[]
    {
        0x50, 0x4B, 0x03, 0x04, 1, 2, 3, 4, 5, 6, 7, 8
    };

    private static async Task<DotOjt> ThemDotAsync(AppDbContext db)
    {
        var dot = new DotOjt
        {
            TenDot = "Äá»£t test",
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 4),
            NgayKetThuc = new DateOnly(2027, 5, 31)
        };
        db.DotOjts.Add(dot);
        await db.SaveChangesAsync();
        return dot;
    }

    [Fact]
    public async Task UploadVaTaiFileBieuMau()
    {
        var db = TestSupport.TaoDb();
        var svc = BieuMauSvc(db, GiaoVu());
        var mau = await svc.TaoAsync(new TaoBieuMauRequest
        {
            TenBieuMau = "PL.04 â€” Káº¿ hoáº¡ch thá»±c táº­p",
            Loai = LoaiBieuMau.KeHoach,
            ThuTu = 1
        });

        var bytes = FileDocxMau();
        var daUpload = await svc.UploadFileAsync(mau.MaBieuMau, "PL04_KeHoach.docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", bytes);
        Assert.True(daUpload.CoFile);
        Assert.Equal("PL04_KeHoach.docx", daUpload.TenFile);
        Assert.Equal(bytes.LongLength, daUpload.KichThuoc);

        var taiXuong = await svc.LayFileAsync(mau.MaBieuMau);
        Assert.Equal(bytes, taiXuong.DuLieu);
        Assert.Equal("PL04_KeHoach.docx", taiXuong.TenFile);

        // Sai magic bytes â†’ 422; SV táº£i lÃªn â†’ 403.
        var loiMagic = await Assert.ThrowsAsync<AppException>(() =>
            svc.UploadFileAsync(mau.MaBieuMau, "x.docx", "application/octet-stream", new byte[] { 1, 2, 3, 4 }));
        Assert.Equal(422, loiMagic.StatusCode);

        var svSvc = BieuMauSvc(db, new FakeCurrentUser { VaiTro = VaiTro.SinhVien });
        var loiQuyen = await Assert.ThrowsAsync<AppException>(() =>
            svSvc.UploadFileAsync(mau.MaBieuMau, "x.docx", "application/octet-stream", bytes));
        Assert.Equal(403, loiQuyen.StatusCode);
    }

    [Fact]
    public async Task CloneChuan_LocTheoMucLoaiMonVaKhongTrung()
    {
        var db = TestSupport.TaoDb();
        var dot = await ThemDotAsync(db);
        var svc = BieuMauSvc(db, GiaoVu());

        var mucHkdn = await svc.TaoMucAsync(new MucBieuMauRequest
        {
            TenMuc = "Há»c ká»³ doanh nghiá»‡p",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            ThuTu = 1
        });
        var mucTttn = await svc.TaoMucAsync(new MucBieuMauRequest
        {
            TenMuc = "Thá»±c táº­p tá»‘t nghiá»‡p",
            LoaiMon = LoaiHocPhan.ThucTapTotNghiep,
            ThuTu = 2
        });

        var mauHkdn = await svc.TaoAsync(new TaoBieuMauRequest { TenBieuMau = "PL.04", Loai = LoaiBieuMau.KeHoach, MaMuc = mucHkdn.MaMuc, ThuTu = 1 });
        await svc.UploadFileAsync(mauHkdn.MaBieuMau, "pl04.docx", "application/octet-stream", FileDocxMau());
        await svc.TaoAsync(new TaoBieuMauRequest { TenBieuMau = "BC TTTN", Loai = LoaiBieuMau.BaoCao, MaMuc = mucTttn.MaMuc, ThuTu = 1 });
        await svc.TaoAsync(new TaoBieuMauRequest { TenBieuMau = "Máº«u dÃ¹ng chung", Loai = LoaiBieuMau.GiayGioiThieu, ThuTu = 9 });

        var lan1 = await svc.NhanBanChuanChoDotAsync(dot.Id, LoaiHocPhan.HocKyDoanhNghiep);
        Assert.Equal(2, lan1.DaNhanBan);

        var lan2 = await svc.NhanBanChuanChoDotAsync(dot.Id, LoaiHocPhan.HocKyDoanhNghiep);
        Assert.Equal(0, lan2.DaNhanBan);
        Assert.Equal(2, lan2.DaCoSan);

        var cuaDot = await db.BieuMaus.Where(b => b.MaDot == dot.Id).ToListAsync();
        Assert.Equal(2, cuaDot.Count);
        Assert.Contains(cuaDot, b => b.TenBieuMau == "PL.04" && b.CoFileLaTrue());
        Assert.DoesNotContain(cuaDot, b => b.TenBieuMau == "BC TTTN");
    }

    [Fact]
    public async Task TaoDot_TruocNgayHieuLucQldt_Tra422_VaNhanBanBieuMauKhiHopLe()
    {
        var db = TestSupport.TaoDb();
        var tbm = TruongBoMon();
        var dotSvc = new DotOjtService(db, tbm, new FakeAuditLogger(), BieuMauSvc(db, tbm));

        var hocPhan = new HocPhan
        {
            TenHocPhan = "Há»c ká»³ doanh nghiá»‡p CNTT",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            MaQldt = "5505333",
            NgayHieuLuc = new DateOnly(2027, 1, 4)
        };
        db.HocPhans.Add(hocPhan);

        var muc = new MucBieuMau { TenMuc = "Há»c ká»³ doanh nghiá»‡p", LoaiMon = LoaiHocPhan.HocKyDoanhNghiep, ThuTu = 1 };
        db.MucBieuMaus.Add(muc);
        db.BieuMaus.Add(new BieuMau { TenBieuMau = "PL.05", Loai = LoaiBieuMau.NhatKy, MaMuc = muc.Id, ThuTu = 2 });
        await db.SaveChangesAsync();

        var loi = await Assert.ThrowsAsync<AppException>(() => dotSvc.TaoAsync(new TaoDotOjtRequest
        {
            MaHocPhan = hocPhan.Id,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 12, 1)
        }));
        Assert.Equal(422, loi.StatusCode);
        Assert.Empty(await db.DotOjts.ToListAsync());

        var dot = await dotSvc.TaoAsync(new TaoDotOjtRequest
        {
            MaHocPhan = hocPhan.Id,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 4)
        });
        Assert.Equal(1, await db.BieuMaus.CountAsync(b => b.MaDot == dot.MaDot && b.TenBieuMau == "PL.05"));
    }

    [Fact]
    public async Task ImportQldt_CapNhatTaoMoiVaBoQua()
    {
        var db = TestSupport.TaoDb();
        db.HocPhans.Add(new HocPhan
        {
            TenHocPhan = "Há»c ká»³ doanh nghiá»‡p CNTT",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            MaQldt = "5505333"
        });
        await db.SaveChangesAsync();

        var svc = new DangKyMonService(db, GiaoVu(), new FakeAuditLogger(), TestSupport.TaoConfig(), new FakeThongBaoNotifier());
        var ketQua = await svc.ImportQldtAsync(new ImportQldtRequest
        {
            DanhSach =
            {
                new DongImportQldt { Dong = 2, MaQldt = "5505333", SoTinChi = 3, NgayHieuLuc = new DateOnly(2027, 1, 4), HocKy = "HK2", NamHoc = "2026-2027" },
                new DongImportQldt { Dong = 3, MaQldt = "5505327", TenHocPhan = "Thá»±c táº­p tá»‘t nghiá»‡p CNTT", LoaiMon = LoaiHocPhan.ThucTapTotNghiep, NgayHieuLuc = new DateOnly(2027, 1, 4) },
                new DongImportQldt { Dong = 4, MaQldt = "9999999", TenHocPhan = "MÃ´n láº¡" }
            }
        });

        Assert.Equal(1, ketQua.DaCapNhat);
        Assert.Equal(1, ketQua.DaTaoMoi);
        Assert.Equal(1, ketQua.BoQua);
        Assert.Equal(0, ketQua.ThatBai);

        var sauCapNhat = await db.HocPhans.FirstAsync(h => h.MaQldt == "5505333");
        Assert.Equal(new DateOnly(2027, 1, 4), sauCapNhat.NgayHieuLuc);
        Assert.Equal("HK2", sauCapNhat.HocKy);

        var svcSv = new DangKyMonService(db, new FakeCurrentUser { VaiTro = VaiTro.SinhVien }, new FakeAuditLogger(), TestSupport.TaoConfig(), new FakeThongBaoNotifier());
        var loi = await Assert.ThrowsAsync<AppException>(() => svcSv.ImportQldtAsync(new ImportQldtRequest
        {
            DanhSach = { new DongImportQldt { Dong = 1, MaQldt = "5505333" } }
        }));
        Assert.Equal(403, loi.StatusCode);
    }

    [Fact]
    public async Task TaoLichBaoCao_ThongBaoChoSinhVienVaGiangVien()
    {
        var db = TestSupport.TaoDb();
        var dot = await ThemDotAsync(db);

        var gvUser = await TestSupport.ThemNguoiDungAsync(db, "gv@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var gv = new GiangVien { MaNguoiDung = gvUser.Id, MaSoGiangVien = "GV001" };
        db.GiangViens.Add(gv);
        var svUser = await TestSupport.ThemNguoiDungAsync(db, "sv@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sv = new SinhVien { MaNguoiDung = svUser.Id, MaSoSinhVien = "SV001" };
        db.SinhViens.Add(sv);
        db.PhienOjts.Add(new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = sv.Id,
            MaDoanhNghiep = "dn-1",
            MaGiangVien = gv.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        });
        await db.SaveChangesAsync();

        var notifier = new FakeThongBaoNotifier();
        var svc = new LichBaoCaoService(db, TruongBoMon(), new FakeAuditLogger(), notifier);
        await svc.TaoAsync(new TaoLichBaoCaoRequest
        {
            MaDot = dot.Id,
            Loai = LoaiLichBaoCao.NhatKy,
            TieuDe = "Ná»™p nháº­t kÃ½ tuáº§n 1",
            HanNop = DateTime.UtcNow.AddDays(14)
        });

        Assert.Contains(notifier.DaGui, t => t.MaNguoiDung == svUser.Id && t.LoaiSuKien == LoaiSuKienThongBao.LichBaoCao);
        Assert.Contains(notifier.DaGui, t => t.MaNguoiDung == gvUser.Id && t.LoaiSuKien == LoaiSuKienThongBao.LichBaoCao);
    }

    [Fact]
    public async Task NhacHan_Nhac7NgayVa1Ngay_HaiThongBaoKhacNhau()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var sinhVien = new SinhVien { MaNguoiDung = sv.Id, MaSoSinhVien = "SV001" };
        db.SinhViens.Add(sinhVien);
        db.PhienOjts.Add(new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = sinhVien.Id,
            MaDoanhNghiep = "dn-1",
            TrangThai = TrangThaiPhienOjt.DangThucTap
        });
        var lich = new LichBaoCao
        {
            MaDot = "dot-1",
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Ná»™p bÃ¡o cÃ¡o cuá»‘i ká»³",
            HanNop = DateTime.UtcNow.AddDays(6)
        };
        db.LichBaoCaos.Add(lich);
        await db.SaveChangesAsync();

        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);
        var job = new NhacHanNopService(db, notifier, NullLogger<NhacHanNopService>.Instance);

        var lan1 = await job.ChayAsync();
        Assert.Equal(1, lan1.SoThongBaoDaGui);
        var lanLapLai = await job.ChayAsync();
        Assert.Equal(0, lanLapLai.SoThongBaoDaGui);

        lich.HanNop = DateTime.UtcNow.AddHours(12);
        await db.SaveChangesAsync();
        var lan2 = await job.ChayAsync();
        Assert.Equal(1, lan2.SoThongBaoDaGui);

        var urls = await db.ThongBaos.Select(t => t.UrlDiDen).ToListAsync();
        Assert.Equal(2, urls.Distinct().Count());
    }

    [Fact]
    public void TinhCacThayDoiQldt_LietKeDungTungTruong()
    {
        var khongThay = DangKyMonService.TinhCacThayDoi(
            "Học kỳ doanh nghiệp CNTT", new DateOnly(2027, 1, 4), 3,
            "Học kỳ doanh nghiệp CNTT", new DateOnly(2027, 1, 4), 3);
        Assert.Empty(khongThay);

        var thay = DangKyMonService.TinhCacThayDoi(
            "Học kỳ doanh nghiệp", null, null,
            "Học kỳ doanh nghiệp CNTT", new DateOnly(2027, 1, 4), 3);
        Assert.Equal(3, thay.Count);
        Assert.Contains(thay, m => m.StartsWith("Tên học phần:"));
        Assert.Contains(thay, m => m.StartsWith("Ngày hiệu lực:"));
        Assert.Contains(thay, m => m.StartsWith("Số tín chỉ:"));
    }

    [Fact]
    public async Task BieuMau_UploadQaMinio_LuuObjectKeyKhongLuuBytea()
    {
        var db = TestSupport.TaoDb();
        var storage = new FakeObjectStorage();
        var svc = new BieuMauService(db, GiaoVu(), new FakeAuditLogger(), storage);
        var mau = await svc.TaoAsync(new TaoBieuMauRequest
        {
            TenBieuMau = "PL.05 — Nhật ký thực tập",
            Loai = LoaiBieuMau.NhatKy,
            ThuTu = 2
        });

        var bytes = FileDocxMau();
        var daUpload = await svc.UploadFileAsync(mau.MaBieuMau, "PL05.docx", "application/octet-stream", bytes);
        Assert.True(daUpload.CoFile);
        Assert.StartsWith("bieu-mau/", storage.LuuTru.Keys.Single());

        var trongDb = await db.BieuMaus.AsNoTracking().FirstAsync(b => b.Id == mau.MaBieuMau);
        Assert.Null(trongDb.DuLieu);
        Assert.False(string.IsNullOrWhiteSpace(trongDb.FileKey));

        var taiXuong = await svc.LayFileAsync(mau.MaBieuMau);
        Assert.Equal(bytes, taiXuong.DuLieu);
    }

    [Fact]
    public void MailTrackingToken_KyVaKiemTraDungSai()
    {
        var token = Ojt.Infrastructure.Notifications.MailTrackingToken.Tao("tb-1", "khoa-bi-mat-test", DateTime.UtcNow.AddDays(1));
        Assert.True(Ojt.Infrastructure.Notifications.MailTrackingToken.HopLeVaChuaHetHan(token, "khoa-bi-mat-test", out var ma));
        Assert.Equal("tb-1", ma);
        Assert.False(Ojt.Infrastructure.Notifications.MailTrackingToken.HopLeVaChuaHetHan(token, "khoa-sai", out _));
        Assert.False(Ojt.Infrastructure.Notifications.MailTrackingToken.HopLeVaChuaHetHan(token + "x", "khoa-bi-mat-test", out _));
        var hetHan = Ojt.Infrastructure.Notifications.MailTrackingToken.Tao("tb-1", "khoa-bi-mat-test", DateTime.UtcNow.AddMinutes(-1));
        Assert.False(Ojt.Infrastructure.Notifications.MailTrackingToken.HopLeVaChuaHetHan(hetHan, "khoa-bi-mat-test", out _));
    }

    [Fact]
    public void MauMailCatalog_DienBienDungVaCoMauChinh()
    {
        Assert.Contains(Ojt.Infrastructure.Notifications.MauMailCatalog.TatCa, m => m.MaMau == "MoiPhongVan");
        Assert.Contains(Ojt.Infrastructure.Notifications.MauMailCatalog.TatCa, m => m.MaMau == "CapTaiKhoanDn");
        var noiDung = Ojt.Infrastructure.Notifications.MauMailCatalog.DienBien(
            "Xin chào {TenNguoiNhan}, vị trí {TenViTri}",
            new Dictionary<string, string?> { ["{TenNguoiNhan}"] = "An", ["{TenViTri}"] = "Backend" });
        Assert.Equal("Xin chào An, vị trí Backend", noiDung);
    }

    [Fact]
    public async Task BaiNop_UploadVaTaiFile_DungDataScope()
    {
        var db = TestSupport.TaoDb();
        var chuBai = await TestSupport.ThemNguoiDungAsync(db, "chu@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var svKhac = await TestSupport.ThemNguoiDungAsync(db, "khac@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sinhVien = new SinhVien { MaNguoiDung = chuBai.Id, MaSoSinhVien = "SV001" };
        db.SinhViens.Add(sinhVien);
        var phien = new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = sinhVien.Id,
            MaDoanhNghiep = "dn-1",
            TrangThai = TrangThaiPhienOjt.DangThucTap
        };
        db.PhienOjts.Add(phien);
        var lich = new LichBaoCao
        {
            MaDot = "dot-1",
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Nộp báo cáo",
            HanNop = DateTime.UtcNow.AddDays(7)
        };
        db.LichBaoCaos.Add(lich);
        var baiNop = new BaiNop
        {
            MaPhien = phien.Id,
            MaLich = lich.Id,
            PhienBan = 1,
            LaPhienBanHienTai = true,
            TenGocFile = "cu.pdf",
            NgayNop = DateTime.UtcNow,
            TrangThaiNop = TrangThaiNopBai.DungHan,
            TrangThaiDuyet = TrangThaiDuyetBaiNop.DaDuyet
        };
        db.BaiNops.Add(baiNop);
        await db.SaveChangesAsync();

        var bytes = new byte[]
        {
            (byte)'%', (byte)'P', (byte)'D', (byte)'F', (byte)'-', 1, 2, 3
        };
        var svcChu = new BaiNopService(db, new FakeCurrentUser
        {
            MaNguoiDung = chuBai.Id,
            VaiTro = VaiTro.SinhVien
        }, new FakeAuditLogger());

        var loiChuaCoFile = await Assert.ThrowsAsync<AppException>(() => svcChu.LayFileAsync(baiNop.Id));
        Assert.Equal(404, loiChuaCoFile.StatusCode);

        var daUpload = await svcChu.UploadFileAsync(baiNop.Id, "BaoCao.pdf", "application/pdf", bytes);
        Assert.True(daUpload.CoFile);
        Assert.Equal("BaoCao.pdf", daUpload.TenGocFile);

        var taiXuong = await svcChu.LayFileAsync(baiNop.Id);
        Assert.Equal(bytes, taiXuong.DuLieu);

        // Sinh viên khác không tải lên/không tải xuống được bài nộp của người khác (404 ẩn tồn tại).
        var svcKhac = new BaiNopService(db, new FakeCurrentUser
        {
            MaNguoiDung = svKhac.Id,
            VaiTro = VaiTro.SinhVien
        }, new FakeAuditLogger());
        var loiUpload = await Assert.ThrowsAsync<AppException>(() =>
            svcKhac.UploadFileAsync(baiNop.Id, "x.pdf", "application/pdf", bytes));
        Assert.Equal(404, loiUpload.StatusCode);
        var loiTai = await Assert.ThrowsAsync<AppException>(() => svcKhac.LayFileAsync(baiNop.Id));
        Assert.Equal(404, loiTai.StatusCode);
    }
    [Fact]
    public async Task NhacHanNopDiem_Nhac7NgayVaChongTrung()
    {
        var db = TestSupport.TaoDb();
        var gvUser = await TestSupport.ThemNguoiDungAsync(db, "gv-han@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var gv = new GiangVien { MaNguoiDung = gvUser.Id, MaSoGiangVien = "GV-HAN" };
        db.GiangViens.Add(gv);
        var dot = new DotOjt
        {
            TenDot = "Đợt hạn điểm",
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 4),
            NgayKetThuc = new DateOnly(2027, 5, 31),
            HanNopDiem = DateTime.UtcNow.AddDays(6)
        };
        db.DotOjts.Add(dot);
        db.PhienOjts.Add(new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = "sv-1",
            MaDoanhNghiep = "dn-1",
            MaGiangVien = gv.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        });
        await db.SaveChangesAsync();

        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);
        var job = new NhacHanNopService(db, notifier, NullLogger<NhacHanNopService>.Instance);

        var lan1 = await job.ChayAsync();
        Assert.Equal(1, lan1.SoDotSapHetHanNopDiem);
        Assert.Equal(1, lan1.SoThongBaoHanDiemDaGui);

        var lan2 = await job.ChayAsync();
        Assert.Equal(0, lan2.SoThongBaoHanDiemDaGui);
    }

    [Fact]
    public async Task NhacNhatKyQuaHan_VaDigest_MoiNgayMotLan()
    {
        var db = TestSupport.TaoDb();
        var gvUser = await TestSupport.ThemNguoiDungAsync(db, "gv-digest@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var mentorUser = await TestSupport.ThemNguoiDungAsync(db, "mentor-digest@gmail.com", vaiTro: VaiTro.NhanVienDN);
        var gv = new GiangVien { MaNguoiDung = gvUser.Id, MaSoGiangVien = "GV-DIG" };
        var mentor = new NhanVienDn { MaNguoiDung = mentorUser.Id, MaDoanhNghiep = "dn-1", VaiTroNoiBo = VaiTroNoiBo.Mentor };
        db.GiangViens.Add(gv);
        db.NhanVienDns.Add(mentor);
        var phien = new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = "sv-1",
            MaDoanhNghiep = "dn-1",
            MaGiangVien = gv.Id,
            MaNhanVien = mentor.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        };
        db.PhienOjts.Add(phien);
        db.NhatKyTuans.Add(new NhatKyTuan
        {
            MaPhien = phien.Id,
            Tuan = 2,
            NgayNop = DateTime.UtcNow.AddDays(-4),
            TrangThaiDuyet = TrangThaiDuyetNhatKy.ChoDuyet
        });
        await db.SaveChangesAsync();

        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);
        var job = new NhacHanNopService(db, notifier, NullLogger<NhacHanNopService>.Instance);

        var lan1 = await job.ChayAsync();
        Assert.Equal(1, lan1.SoMentorDuocNhacNhatKy);
        Assert.True(lan1.SoDigestDaGui >= 1);

        var lan2 = await job.ChayAsync();
        Assert.Equal(0, lan2.SoMentorDuocNhacNhatKy);
        Assert.Equal(0, lan2.SoDigestDaGui);
    }

    [Fact]
    public async Task ThongKeDnTheoDot_DemDungVaChanSinhVien()
    {
        var db = TestSupport.TaoDb();
        var dot = await ThemDotAsync(db);
        var dn = new DoanhNghiep { TenDoanhNghiep = "Công ty Test", MaSoThue = "0399999997", TrangThai = TrangThaiDoanhNghiep.DangHopTac };
        db.DoanhNghieps.Add(dn);
        var bai = new BaiTuyenDung
        {
            MaDot = dot.Id,
            MaDoanhNghiep = dn.Id,
            TenViTri = "Dev test",
            SoLuong = 5,
            SoLuongConLai = 5,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        };
        db.BaiTuyenDungs.Add(bai);
        db.HoSoUngTuyens.Add(new HoSoUngTuyen { MaSinhVien = "sv-1", MaBai = bai.Id });
        db.HoSoUngTuyens.Add(new HoSoUngTuyen { MaSinhVien = "sv-2", MaBai = bai.Id });
        var phien = new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = "sv-1",
            MaDoanhNghiep = dn.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        };
        db.PhienOjts.Add(phien);
        db.DanhGiaThucTaps.Add(new DanhGiaThucTap
        {
            MaPhien = phien.Id,
            MaBoRubric = "rb-1",
            MaNhanVienCham = "nv-1",
            DiemTong = 80m,
            TrangThai = TrangThaiDanhGia.DaCham
        });
        await db.SaveChangesAsync();

        var svc = new Ojt.Infrastructure.Companies.DoanhNghiepService(db, GiaoVu(), new FakeAuditLogger(),
            new FakeEmailSender(), new FakeThongBaoNotifier(), TestSupport.TaoConfig());
        var ketQua = await svc.ThongKeTheoDotAsync(dot.Id);
        var dongDn = Assert.Single(ketQua.DoanhNghieps.Where(x => x.MaDoanhNghiep == dn.Id));
        Assert.Equal(1, dongDn.SoBaiTuyenDung);
        Assert.Equal(2, dongDn.SoHoSoUngTuyen);
        Assert.Equal(1, dongDn.SoPhienThucTap);
        Assert.Equal(80m, dongDn.DiemTrungBinhDn);

        var svcSv = new Ojt.Infrastructure.Companies.DoanhNghiepService(db, new FakeCurrentUser { VaiTro = VaiTro.SinhVien },
            new FakeAuditLogger(), new FakeEmailSender(), new FakeThongBaoNotifier(), TestSupport.TaoConfig());
        var loi = await Assert.ThrowsAsync<AppException>(() => svcSv.ThongKeTheoDotAsync(dot.Id));
        Assert.Equal(403, loi.StatusCode);
    }

    [Fact]
    public void TachDongQldt_DocDuocBangDanhMuc()
    {
        var html = """
            <table id="tableLHP">
            <tr><th>STT</th><th>Mã HP</th><th>Tên LHP</th><th>Tên Học Phần</th><th>Số TC</th><th>Ngày hiệu lực</th></tr>
            <tr><td>1</td><td>5505333</td><td>226HKDNCNTT01</td><td>Học kỳ doanh nghiệp CNTT</td><td>3.0</td><td>04/01/2027</td></tr>
            <tr><td>2</td><td>KD5505327</td><td>226TTTNCNTT01</td><td>Thực tập tốt nghiệp CNTT</td><td>3</td><td>04/01/2027</td></tr>
            </table>
            """;
        var cacDong = DangKyMonService.TachDongQldt(html);
        Assert.Equal(2, cacDong.Count);
        Assert.Equal("5505333", cacDong[0].MaQldtRaw);
        Assert.Equal(new DateOnly(2027, 1, 4), cacDong[0].NgayHieuLuc);
        Assert.Equal(3, cacDong[0].SoTinChi);
        Assert.Equal("KD5505327", cacDong[1].MaQldtRaw);
    }
    [Fact]
    public async Task BaiNop_DanhSachChuaCham_LocPhiaServerVaDemDungTong()
    {
        var db = TestSupport.TaoDb();
        var svUser = await TestSupport.ThemNguoiDungAsync(db, "sv-chua-cham@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sinhVien2 = new SinhVien { MaNguoiDung = svUser.Id, MaSoSinhVien = "SV002" };
        db.SinhViens.Add(sinhVien2);
        var phien = new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = sinhVien2.Id,
            MaDoanhNghiep = "dn-1",
            TrangThai = TrangThaiPhienOjt.DangThucTap
        };
        db.PhienOjts.Add(phien);
        var lichCham = new LichBaoCao
        {
            MaDot = "dot-1",
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Nộp báo cáo",
            HanNop = DateTime.UtcNow.AddDays(7)
        };
        db.LichBaoCaos.Add(lichCham);
        await db.SaveChangesAsync();

        void ThemBai(int phienBan, decimal? diem)
        {
            db.BaiNops.Add(new BaiNop
            {
                MaPhien = phien.Id,
                MaLich = lichCham.Id,
                PhienBan = phienBan,
                LaPhienBanHienTai = true,
                TenGocFile = "a.pdf",
                NgayNop = DateTime.UtcNow,
                TrangThaiNop = TrangThaiNopBai.DungHan,
                TrangThaiDuyet = TrangThaiDuyetBaiNop.DaDuyet,
                Diem = diem
            });
        }
        ThemBai(1, null);
        ThemBai(2, 8m);
        await db.SaveChangesAsync();

        var svc = new BaiNopService(db, new FakeCurrentUser { MaNguoiDung = svUser.Id, VaiTro = VaiTro.SinhVien }, new FakeAuditLogger());
        var chuaCham = await svc.DanhSachAsync(new BaiNopQuery { ChuaCham = true, LaPhienBanHienTai = true });
        Assert.Equal(1, chuaCham.TotalItems);
        Assert.Single(chuaCham.Items);
        var daCham = await svc.DanhSachAsync(new BaiNopQuery { ChuaCham = false, LaPhienBanHienTai = true });
        Assert.Equal(1, daCham.TotalItems);
    }

    [Fact]
    public void MailHtml_DungDuocLinkTuyetDoiVaChaoTheoTen()
    {
        var html = Ojt.Infrastructure.Notifications.MailHtmlBuilder.Dung(
            "Nhắc hạn nộp", "Lịch nộp sắp hết hạn.", "/lich-bao-cao?x=1", "https://ojt-ute.vercel.app/", "Phan Công Phước");
        Assert.Contains("https://ojt-ute.vercel.app/lich-bao-cao?x=1", html);
        Assert.Contains("Xin chào", html);
        Assert.Contains("Phan C", html);
        Assert.Contains("Hệ thống Quản lý Thực tập tốt nghiệp (OJT)", html);
        Assert.Contains("Mở trong hệ thống OJT", html);
        Assert.Null(Ojt.Infrastructure.Notifications.MailHtmlBuilder.TaoLinkTuyetDoi("/x", null));
        Assert.Equal("https://example.com/a", Ojt.Infrastructure.Notifications.MailHtmlBuilder.TaoLinkTuyetDoi("https://example.com/a", "https://ojt-ute.vercel.app"));
    }
    [Fact]
    public async Task GuiThongBaoTheoDot_TruongBoMonVaGiangVien_DungPhamVi()
    {
        var db = TestSupport.TaoDb();
        var dot = await ThemDotAsync(db);

        var tbmUser = await TestSupport.ThemNguoiDungAsync(db, "tbm@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var gvUser = await TestSupport.ThemNguoiDungAsync(db, "gvhd@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var gvKhacUser = await TestSupport.ThemNguoiDungAsync(db, "gvkhac@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var svUser = await TestSupport.ThemNguoiDungAsync(db, "sv-dot@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var mentorUser = await TestSupport.ThemNguoiDungAsync(db, "mentor-dot@gmail.com", vaiTro: VaiTro.NhanVienDN);

        var gv = new GiangVien { MaNguoiDung = gvUser.Id, MaSoGiangVien = "GV-DOT" };
        var gvKhac = new GiangVien { MaNguoiDung = gvKhacUser.Id, MaSoGiangVien = "GV-KHAC" };
        var mentor = new NhanVienDn { MaNguoiDung = mentorUser.Id, MaDoanhNghiep = "dn-dot", VaiTroNoiBo = VaiTroNoiBo.Mentor };
        var sinhVien = new SinhVien { MaNguoiDung = svUser.Id, MaSoSinhVien = "SV-DOT" };
        db.GiangViens.AddRange(gv, gvKhac);
        db.NhanVienDns.Add(mentor);
        db.SinhViens.Add(sinhVien);
        db.PhienOjts.Add(new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = sinhVien.Id,
            MaDoanhNghiep = "dn-dot",
            MaGiangVien = gv.Id,
            MaNhanVien = mentor.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        });
        await db.SaveChangesAsync();

        var notifier = new FakeThongBaoNotifier();

        // Trưởng bộ môn (kiêm nhiệm qua VaiTroPhu) gửi cho GV của đợt.
        var svcTbm = new Ojt.Infrastructure.Notifications.ThongBaoService(db,
            new FakeCurrentUser { MaNguoiDung = tbmUser.Id, VaiTro = VaiTro.GiangVien, VaiTroPhu = VaiTro.TrungBoMon }, notifier);
        var kq1 = await svcTbm.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id,
            NhomTrienKhai = "GiangVienCuaDot",
            TieuDe = "Nhắc nộp phiếu điểm",
            NoiDung = "GVHD nộp phiếu trước thứ Sáu.",
            GuiMail = true
        });
        Assert.Equal(1, kq1.SoNguoiNhan);
        Assert.Contains(notifier.DaGui, t => t.MaNguoiDung == gvUser.Id);

        // Giảng viên chỉ gửi được cho sinh viên của mình trong đợt.
        notifier.DaGui.Clear();
        var svcGv = new Ojt.Infrastructure.Notifications.ThongBaoService(db,
            new FakeCurrentUser { MaNguoiDung = gvUser.Id, VaiTro = VaiTro.GiangVien }, notifier);
        var kq2 = await svcGv.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id,
            NhomTrienKhai = "SinhVienCuaToi",
            TieuDe = "Nhắc nộp nhật ký",
            NoiDung = "Nộp nhật ký tuần này trước Chủ nhật.",
            GuiMail = true
        });
        Assert.Equal(1, kq2.SoNguoiNhan);
        Assert.Contains(notifier.DaGui, t => t.MaNguoiDung == svUser.Id);

        // GV khác (không phụ trách phiên nào của đợt) -> không có người nhận thuộc phạm vi.
        var svcKhac = new Ojt.Infrastructure.Notifications.ThongBaoService(db,
            new FakeCurrentUser { MaNguoiDung = gvKhacUser.Id, VaiTro = VaiTro.GiangVien }, notifier);
        var loi = await Assert.ThrowsAsync<AppException>(() => svcKhac.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id,
            NhomTrienKhai = "SinhVienCuaToi",
            TieuDe = "Lạc phạm vi",
            NoiDung = "Không gửi được.",
            GuiMail = true
        }));
        Assert.Equal(404, loi.StatusCode);
    }
    [Fact]
    public async Task GuiThongBao_GvhdThuan_ChiTrongPhamViPhienVaKhongBroadcast()
    {
        var db = TestSupport.TaoDb();
        var dot = await ThemDotAsync(db);

        var gvUser = await TestSupport.ThemNguoiDungAsync(db, "gv-scope@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var gvKhacUser = await TestSupport.ThemNguoiDungAsync(db, "gv-khac2@ute.udn.vn", vaiTro: VaiTro.GiangVien);
        var mentorCuaToiUser = await TestSupport.ThemNguoiDungAsync(db, "mentor-minh@gmail.com", vaiTro: VaiTro.NhanVienDN);
        var mentorKhacUser = await TestSupport.ThemNguoiDungAsync(db, "mentor-khac@gmail.com", vaiTro: VaiTro.NhanVienDN);
        var svKhacUser = await TestSupport.ThemNguoiDungAsync(db, "sv-khac@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);

        var gv = new GiangVien { MaNguoiDung = gvUser.Id, MaSoGiangVien = "GV-SCOPE" };
        var gvKhac = new GiangVien { MaNguoiDung = gvKhacUser.Id, MaSoGiangVien = "GV-KHAC2" };
        var mentorCuaToi = new NhanVienDn { MaNguoiDung = mentorCuaToiUser.Id, MaDoanhNghiep = "dn-minh", VaiTroNoiBo = VaiTroNoiBo.Mentor };
        var mentorKhac = new NhanVienDn { MaNguoiDung = mentorKhacUser.Id, MaDoanhNghiep = "dn-khac", VaiTroNoiBo = VaiTroNoiBo.Mentor };
        var svKhac = new SinhVien { MaNguoiDung = svKhacUser.Id, MaSoSinhVien = "SV-KHAC2" };
        db.GiangViens.AddRange(gv, gvKhac);
        db.NhanVienDns.AddRange(mentorCuaToi, mentorKhac);
        db.SinhViens.Add(svKhac);
        db.PhienOjts.AddRange(
            new PhienOjt
            {
                MaDot = dot.Id, MaSinhVien = svKhac.Id, MaDoanhNghiep = "dn-minh",
                MaGiangVien = gv.Id, MaNhanVien = mentorCuaToi.Id, TrangThai = TrangThaiPhienOjt.DangThucTap
            },
            new PhienOjt
            {
                MaDot = dot.Id, MaSinhVien = svKhac.Id, MaDoanhNghiep = "dn-khac",
                MaGiangVien = gvKhac.Id, MaNhanVien = mentorKhac.Id, TrangThai = TrangThaiPhienOjt.DangThucTap
            });
        await db.SaveChangesAsync();

        var notifier = new FakeThongBaoNotifier();
        var svcGv = new Ojt.Infrastructure.Notifications.ThongBaoService(db,
            new FakeCurrentUser { MaNguoiDung = gvUser.Id, VaiTro = VaiTro.GiangVien }, notifier);

        // Mentor của đợt: GVHD chỉ gửi được cho mentor thuộc phiên mình phụ trách.
        var kq = await svcGv.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id, NhomTrienKhai = "MentorCuaDot",
            TieuDe = "Nhắc duyệt nhật ký", NoiDung = "Kiểm tra nhật ký tuần này.", GuiMail = true
        });
        Assert.Equal(1, kq.SoNguoiNhan);
        Assert.Contains(notifier.DaGui, t => t.MaNguoiDung == mentorCuaToiUser.Id);
        Assert.DoesNotContain(notifier.DaGui, t => t.MaNguoiDung == mentorKhacUser.Id);

        // GVHD không được broadcast theo vai trò.
        var loiBroadcast = await Assert.ThrowsAsync<AppException>(() => svcGv.GuiAsync(new GuiThongBaoRequest
        {
            VaiTro = VaiTro.SinhVien, TieuDe = "Broadcast", NoiDung = "Không được"
        }));
        Assert.Equal(403, loiBroadcast.StatusCode);

        // GVHD không được gửi cho toàn bộ giảng viên của đợt.
        var loiGv = await Assert.ThrowsAsync<AppException>(() => svcGv.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id, NhomTrienKhai = "GiangVienCuaDot",
            TieuDe = "GV", NoiDung = "Không được"
        }));
        Assert.Equal(403, loiGv.StatusCode);

        // Mentor (Nhân viên DN) không được gửi thông báo.
        var svcMentor = new Ojt.Infrastructure.Notifications.ThongBaoService(db,
            new FakeCurrentUser { MaNguoiDung = mentorCuaToiUser.Id, VaiTro = VaiTro.NhanVienDN }, notifier);
        var loiMentor = await Assert.ThrowsAsync<AppException>(() => svcMentor.GuiAsync(new GuiThongBaoRequest
        {
            MaDot = dot.Id, NhomTrienKhai = "SinhVienCuaDot",
            TieuDe = "Mentor", NoiDung = "Không được"
        }));
        Assert.Equal(403, loiMentor.StatusCode);
    }
    [Fact]
    public async Task NhanBanRubric_SangDotKhacLaBanNhapGiuNguyenTieuChi()
    {
        var db = TestSupport.TaoDb();
        var dotNguon = await ThemDotAsync(db);
        var dotDich = new DotOjt
        {
            TenDot = "Đợt đích nhân bản",
            HocKy = "HK1",
            NamHoc = "2027-2028",
            NgayBatDau = new DateOnly(2027, 8, 1),
            NgayKetThuc = new DateOnly(2027, 12, 31)
        };
        db.DotOjts.Add(dotDich);
        await db.SaveChangesAsync();

        var svc = new Ojt.Infrastructure.Scoring.RubricService(db, GiaoVu(), new FakeAuditLogger());
        var nguon = await svc.TaoAsync(new Ojt.Application.Scoring.Dtos.TaoBoRubricRequest
        {
            MaDot = dotNguon.Id,
            Loai = "DN",
            TenBo = "Rubric DN mẫu",
            TieuChis = new List<Ojt.Application.Scoring.Dtos.TieuChiRubricRequest>
            {
                new() { TenTieuChi = "Thái độ", TrongSo = 40 },
                new() { TenTieuChi = "Chuyên môn", TrongSo = 60 }
            }
        });

        var banSao = await svc.NhanBanAsync(new Ojt.Application.Scoring.Dtos.NhanBanBoRubricRequest
        {
            MaBoRubricNguon = nguon.MaBoRubric,
            MaDotDich = dotDich.Id
        });

        Assert.Equal(dotDich.Id, banSao.MaDot);
        Assert.Equal(TrangThaiBoRubric.NgungHoatDong, banSao.TrangThai);
        Assert.Equal(2, banSao.SoTieuChi);
        Assert.Equal(100, banSao.TongTrongSo);
        Assert.Contains("bản nháp", banSao.TenBo);
        Assert.NotEqual(nguon.MaBoRubric, banSao.MaBoRubric);
    }
}

internal sealed class FakeObjectStorage : Ojt.Application.Storage.IFileStorage
{
    public Dictionary<string, byte[]> LuuTru { get; } = new();
    public bool DungObjectStorage => true;
    public Task<string> LuuAsync(string thuMuc, string maDinhDanh, string tenFile, byte[] duLieu, string? contentType, CancellationToken cancellationToken = default)
    {
        var key = $"{thuMuc}/{maDinhDanh}/{tenFile}";
        LuuTru[key] = duLieu;
        return Task.FromResult(key);
    }
    public Task<byte[]?> DocAsync(string? objectKey, CancellationToken cancellationToken = default)
        => Task.FromResult(objectKey is not null && LuuTru.TryGetValue(objectKey, out var data) ? data : null);

}

internal static class BieuMauTestExt
{
    public static bool CoFileLaTrue(this BieuMau b) => b.DuLieu is { Length: > 0 };
}

