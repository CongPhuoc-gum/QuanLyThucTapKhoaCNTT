using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ojt.Application.Audit;
using Ojt.Application.Audit.Dtos;
using Ojt.Application.Audit.Validators;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Application.Notifications.Validators;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Audit;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Notifications;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử P5: thông báo trong ứng dụng, gửi email qua notifier, job nhắc hạn nộp
/// và API tra cứu nhật ký hệ thống.
/// </summary>
public class NotificationServiceTests
{
    // -------------------------------------------------------------------
    // Validator
    // -------------------------------------------------------------------
    [Fact]
    public void Validator_GuiThongBao_ThieuNguoiNhan_KhongHopLe()
    {
        var ketQua = new GuiThongBaoRequestValidator().Validate(new GuiThongBaoRequest
        {
            TieuDe = "Thông báo",
            NoiDung = "Nội dung"
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "maNguoiDung");
    }

    [Fact]
    public void Validator_GuiThongBao_ChonCaNguoiNhanVaVaiTro_KhongHopLe()
    {
        var ketQua = new GuiThongBaoRequestValidator().Validate(new GuiThongBaoRequest
        {
            MaNguoiDung = Guid.NewGuid().ToString(),
            VaiTro = VaiTro.SinhVien,
            TieuDe = "Thông báo",
            NoiDung = "Nội dung"
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "vaiTro");
    }

    [Fact]
    public void Validator_GuiThongBao_HopLe()
    {
        var ketQua = new GuiThongBaoRequestValidator().Validate(new GuiThongBaoRequest
        {
            VaiTro = VaiTro.SinhVien,
            TieuDe = "Thông báo",
            NoiDung = "Nội dung"
        });

        Assert.True(ketQua.IsValid);
    }

    [Fact]
    public void Validator_ThongBaoQuery_LoaiSuKienSai_KhongHopLe()
    {
        var ketQua = new ThongBaoQueryValidator().Validate(new ThongBaoQuery { LoaiSuKien = "KHONG_TON_TAI" });
        Assert.False(ketQua.IsValid);
    }

    [Fact]
    public void Validator_NhatKyQuery_HanhDongSai_KhongHopLe()
    {
        var ketQua = new NhatKyHeThongQueryValidator().Validate(new NhatKyHeThongQuery { HanhDong = "IN" });
        Assert.False(ketQua.IsValid);
    }

    // -------------------------------------------------------------------
    // Notifier
    // -------------------------------------------------------------------
    [Fact]
    public async Task Notifier_LuuThongBaoVaGuiMailThanhCong()
    {
        var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var email = new FakeEmailSender();
        var notifier = new ThongBaoNotifier(db, email, NullLogger<ThongBaoNotifier>.Instance);

        var ketQua = await notifier.GuiAsync(
            nguoiDung.Id,
            LoaiSuKienThongBao.CongBoDiem,
            "Điểm đã công bố",
            "Điểm tổng kết của bạn là 87.",
            "/diem-tong-ket/abc");

        Assert.NotNull(ketQua);
        Assert.True(ketQua!.DaGuiMail);
        Assert.Single(email.DaGui);
        Assert.Equal(1, await db.ThongBaos.CountAsync());
    }

    [Fact]
    public async Task Notifier_NguoiDungKhongTonTai_TraVeNull()
    {
        var db = TestSupport.TaoDb();
        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);

        var ketQua = await notifier.GuiAsync(Guid.NewGuid().ToString(), LoaiSuKienThongBao.HeThong, "A", "B");

        Assert.Null(ketQua);
        Assert.Equal(0, await db.ThongBaos.CountAsync());
    }

    [Fact]
    public async Task Notifier_GuiMailThatBai_VanLuuThongBao()
    {
        var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var notifier = new ThongBaoNotifier(db, new FakeEmailSenderThatBai(), NullLogger<ThongBaoNotifier>.Instance);

        var ketQua = await notifier.GuiAsync(nguoiDung.Id, LoaiSuKienThongBao.HeThong, "A", "B");

        Assert.NotNull(ketQua);
        Assert.False(ketQua!.DaGuiMail);
        Assert.Equal(1, await db.ThongBaos.CountAsync());
    }

    [Fact]
    public async Task Notifier_CatNoiDungDai_DungGioiHanBang()
    {
        var db = TestSupport.TaoDb();
        var nguoiDung = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);

        var ketQua = await notifier.GuiAsync(
            nguoiDung.Id, LoaiSuKienThongBao.HeThong, new string('a', 200), new string('b', 1200));

        Assert.Equal(150, ketQua!.TieuDe.Length);
        Assert.Equal(1000, ketQua.NoiDung.Length);
    }

    // -------------------------------------------------------------------
    // ThongBaoService
    // -------------------------------------------------------------------
    [Fact]
    public async Task DanhSach_ChiThayThongBaoCuaMinh()
    {
        var db = TestSupport.TaoDb();
        var sv1 = await TestSupport.ThemNguoiDungAsync(db, "sv1@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sv2 = await TestSupport.ThemNguoiDungAsync(db, "sv2@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        db.ThongBaos.AddRange(TaoThongBao(sv1.Id, "Của SV1"), TaoThongBao(sv2.Id, "Của SV2"));
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv1.Id, VaiTro = VaiTro.SinhVien });
        var ketQua = await service.DanhSachAsync(new ThongBaoQuery());

        Assert.Equal(1, ketQua.TotalItems);
        Assert.Equal("Của SV1", ketQua.Items[0].TieuDe);
    }

    [Fact]
    public async Task DanhSach_LocChuaDoc()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var daDoc = TaoThongBao(sv.Id, "Đã đọc");
        daDoc.DaDoc = true;
        db.ThongBaos.AddRange(TaoThongBao(sv.Id, "Chưa đọc"), daDoc);
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });
        var ketQua = await service.DanhSachAsync(new ThongBaoQuery { DaDoc = false });

        Assert.Equal(1, ketQua.TotalItems);
        Assert.Equal("Chưa đọc", ketQua.Items[0].TieuDe);
    }

    [Fact]
    public async Task DemChuaDoc_DemDung()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        db.ThongBaos.AddRange(TaoThongBao(sv.Id, "1"), TaoThongBao(sv.Id, "2"));
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });
        var ketQua = await service.DemChuaDocAsync();

        Assert.Equal(2, ketQua.SoChuaDoc);
    }

    [Fact]
    public async Task DanhDauDaDoc_CapNhatNgayDoc()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var thongBao = TaoThongBao(sv.Id, "A");
        db.ThongBaos.Add(thongBao);
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });
        var ketQua = await service.DanhDauDaDocAsync(thongBao.Id);

        Assert.True(ketQua.DaDoc);
        Assert.NotNull(ketQua.NgayDoc);
    }

    [Fact]
    public async Task DanhDauDaDoc_ThongBaoNguoiKhac_404()
    {
        var db = TestSupport.TaoDb();
        var sv1 = await TestSupport.ThemNguoiDungAsync(db, "sv1@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sv2 = await TestSupport.ThemNguoiDungAsync(db, "sv2@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var thongBao = TaoThongBao(sv2.Id, "Của SV2");
        db.ThongBaos.Add(thongBao);
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv1.Id, VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.DanhDauDaDocAsync(thongBao.Id));
        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task DanhDauTatCaDaDoc_TraVeSoLuong()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        db.ThongBaos.AddRange(TaoThongBao(sv.Id, "1"), TaoThongBao(sv.Id, "2"));
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });
        var soLuong = await service.DanhDauTatCaDaDocAsync();

        Assert.Equal(2, soLuong);
        Assert.Equal(0, (await service.DemChuaDocAsync()).SoChuaDoc);
    }

    [Fact]
    public async Task Gui_SinhVienKhongCoQuyen_403()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(new GuiThongBaoRequest
        {
            MaNguoiDung = sv.Id,
            TieuDe = "A",
            NoiDung = "B"
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Gui_TheoVaiTro_TaoChoTatCaNguoiDung()
    {
        var db = TestSupport.TaoDb();
        var giaoVu = await TestSupport.ThemNguoiDungAsync(db, "gv@ute.udn.vn", vaiTro: VaiTro.GiaoVu);
        var sv1 = await TestSupport.ThemNguoiDungAsync(db, "sv1@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var sv2 = await TestSupport.ThemNguoiDungAsync(db, "sv2@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);
        var service = new ThongBaoService(
            db, new FakeCurrentUser { MaNguoiDung = giaoVu.Id, VaiTro = VaiTro.GiaoVu }, notifier);

        var ketQua = await service.GuiAsync(new GuiThongBaoRequest
        {
            VaiTro = VaiTro.SinhVien,
            TieuDe = "Thông báo chung",
            NoiDung = "Nội dung chung"
        });

        Assert.Equal(2, ketQua.SoNguoiNhan);
        var maNds = await db.ThongBaos.Select(x => x.MaNguoiDung).ToListAsync();
        Assert.Contains(sv1.Id, maNds);
        Assert.Contains(sv2.Id, maNds);
    }

    [Fact]
    public async Task Gui_NguoiNhanKhongTonTai_404()
    {
        var db = TestSupport.TaoDb();
        var giaoVu = await TestSupport.ThemNguoiDungAsync(db, "gv@ute.udn.vn", vaiTro: VaiTro.GiaoVu);
        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = giaoVu.Id, VaiTro = VaiTro.GiaoVu });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(new GuiThongBaoRequest
        {
            MaNguoiDung = Guid.NewGuid().ToString(),
            TieuDe = "A",
            NoiDung = "B"
        }));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Xoa_LaXoaMem_KhongConTrongDanhSach()
    {
        var db = TestSupport.TaoDb();
        var sv = await TestSupport.ThemNguoiDungAsync(db, vaiTro: VaiTro.SinhVien);
        var thongBao = TaoThongBao(sv.Id, "A");
        db.ThongBaos.Add(thongBao);
        await db.SaveChangesAsync();

        var service = TaoService(db, new FakeCurrentUser { MaNguoiDung = sv.Id, VaiTro = VaiTro.SinhVien });
        await service.XoaAsync(thongBao.Id);

        var ketQua = await service.DanhSachAsync(new ThongBaoQuery());
        Assert.Equal(0, ketQua.TotalItems);
        Assert.True((await db.ThongBaos.IgnoreQueryFilters().SingleAsync()).DaXoa);
    }

    // -------------------------------------------------------------------
    // Nhắc hạn nộp
    // -------------------------------------------------------------------
    [Fact]
    public async Task NhacHanNop_TaoThongBaoVaChongTrung()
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
        db.LichBaoCaos.Add(new LichBaoCao
        {
            MaDot = "dot-1",
            Loai = LoaiLichBaoCao.NhatKy,
            TieuDe = "Nộp nhật ký tuần 4",
            HanNop = DateTime.UtcNow.AddDays(2)
        });
        await db.SaveChangesAsync();

        var email = new FakeEmailSender();
        var notifier = new ThongBaoNotifier(db, email, NullLogger<ThongBaoNotifier>.Instance);
        var job = new NhacHanNopService(db, notifier, NullLogger<NhacHanNopService>.Instance);

        var lan1 = await job.ChayAsync();
        var lan2 = await job.ChayAsync();

        Assert.Equal(1, lan1.SoLichSapHetHan);
        Assert.Equal(1, lan1.SoThongBaoDaGui);
        Assert.Equal(0, lan2.SoThongBaoDaGui);
        Assert.Equal(1, lan2.SoThongBaoBoQua);
        Assert.Single(email.DaGui);
        var thongBao = await db.ThongBaos.SingleAsync();
        Assert.Equal(LoaiSuKienThongBao.NhacHanNop, thongBao.LoaiSuKien);
    }

    [Fact]
    public async Task NhacHanNop_BoQuaLichConXaHan()
    {
        var db = TestSupport.TaoDb();
        db.LichBaoCaos.Add(new LichBaoCao
        {
            MaDot = "dot-1",
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Nộp báo cáo",
            HanNop = DateTime.UtcNow.AddDays(10)
        });
        await db.SaveChangesAsync();

        var notifier = new ThongBaoNotifier(db, new FakeEmailSender(), NullLogger<ThongBaoNotifier>.Instance);
        var job = new NhacHanNopService(db, notifier, NullLogger<NhacHanNopService>.Instance);

        var ketQua = await job.ChayAsync();

        Assert.Equal(0, ketQua.SoLichSapHetHan);
        Assert.Equal(0, ketQua.SoThongBaoDaGui);
    }

    // -------------------------------------------------------------------
    // Nhật ký hệ thống
    // -------------------------------------------------------------------
    [Fact]
    public async Task NhatKy_LocTheoBangVaHanhDong()
    {
        var db = TestSupport.TaoDb();
        var admin = await TestSupport.ThemNguoiDungAsync(db, "admin@ute.udn.vn", vaiTro: VaiTro.Admin);
        db.NhatKyHeThongs.AddRange(
            new NhatKyHeThong
            {
                MaNguoiDung = admin.Id,
                HanhDong = HanhDong.Them,
                TenBang = TenBang.PhienOjt,
                MaBanGhi = "p1",
                MoTa = "Tạo phiên"
            },
            new NhatKyHeThong
            {
                MaNguoiDung = admin.Id,
                HanhDong = HanhDong.KhoaDiem,
                TenBang = TenBang.DiemTongKet,
                MaBanGhi = "d1",
                MoTa = "Khóa điểm"
            });
        await db.SaveChangesAsync();

        var service = new NhatKyHeThongService(db);
        var ketQua = await service.DanhSachAsync(new NhatKyHeThongQuery
        {
            TenBang = TenBang.DiemTongKet,
            HanhDong = HanhDong.KhoaDiem
        });

        Assert.Equal(1, ketQua.TotalItems);
        Assert.Equal("Khóa điểm", ketQua.Items[0].MoTa);
    }

    [Fact]
    public async Task NhatKy_ChiTietKemThongTinNguoiDung()
    {
        var db = TestSupport.TaoDb();
        var admin = await TestSupport.ThemNguoiDungAsync(db, "admin@ute.udn.vn", vaiTro: VaiTro.Admin);
        var log = new NhatKyHeThong
        {
            MaNguoiDung = admin.Id,
            HanhDong = HanhDong.Sua,
            TenBang = TenBang.BaiTuyenDung,
            MaBanGhi = "b1",
            MoTa = "Duyệt bài"
        };
        db.NhatKyHeThongs.Add(log);
        await db.SaveChangesAsync();

        var service = new NhatKyHeThongService(db);
        var ketQua = await service.ChiTietAsync(log.Id);

        Assert.Equal("admin@ute.udn.vn", ketQua.EmailNguoiDung);
        Assert.Equal("Duyệt bài", ketQua.MoTa);
    }

    [Fact]
    public async Task NhatKy_ChiTietKhongTonTai_404()
    {
        var db = TestSupport.TaoDb();
        var service = new NhatKyHeThongService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.ChiTietAsync(Guid.NewGuid().ToString()));
        Assert.Equal(404, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // Gửi mail theo mẫu (trang Gửi mail riêng)
    // -------------------------------------------------------------------
    [Fact]
    public async Task GuiMailTheoMau_ToiNguoiDungHeThong_TaoThongBaoVaGuiMail()
    {
        var db = TestSupport.TaoDb();
        var giaoVu = await TestSupport.ThemNguoiDungAsync(db, "gv@ute.udn.vn", vaiTro: VaiTro.GiaoVu);
        var sv = await TestSupport.ThemNguoiDungAsync(db, "sv@sv.ute.udn.vn", vaiTro: VaiTro.SinhVien);
        var email = new FakeEmailSender();
        var service = new ThongBaoService(
            db,
            new FakeCurrentUser { MaNguoiDung = giaoVu.Id, VaiTro = VaiTro.GiaoVu },
            new ThongBaoNotifier(db, email, NullLogger<ThongBaoNotifier>.Instance),
            email);

        var ketQua = await service.GuiMailTheoMauAsync(new GuiMailTheoMauRequest
        {
            MaMau = "CongBoDiem",
            MaNguoiDung = sv.Id,
            TieuDe = "Đã công bố điểm đợt HK2",
            NoiDung = "Điểm tổng kết đợt HK2 đã được công bố."
        });

        Assert.Equal(1, ketQua.SoNguoiNhan);
        Assert.True(ketQua.ThongBaos[0].DaGuiMail);
        Assert.Contains("sv@sv.ute.udn.vn", email.DaGui);
    }

    [Fact]
    public async Task GuiMailTheoMau_EmailTrucTiep_NhanVienDnNgoai()
    {
        var db = TestSupport.TaoDb();
        var tbm = await TestSupport.ThemNguoiDungAsync(db, "tbm@ute.udn.vn", vaiTro: VaiTro.TrungBoMon);
        var email = new FakeEmailSender();
        var service = new ThongBaoService(
            db,
            new FakeCurrentUser { MaNguoiDung = tbm.Id, VaiTro = VaiTro.TrungBoMon },
            new ThongBaoNotifier(db, email, NullLogger<ThongBaoNotifier>.Instance),
            email);

        var ketQua = await service.GuiMailTheoMauAsync(new GuiMailTheoMauRequest
        {
            MaMau = "ThuCamOnDn",
            EmailNhan = "hr@congty.example",
            TenNguoiNhan = "HR",
            TieuDe = "Cảm ơn doanh nghiệp",
            NoiDung = "Kính gửi Công ty ABC, cảm ơn đã hợp tác."
        });

        Assert.Equal(1, ketQua.SoNguoiNhan);
        Assert.True(ketQua.ThongBaos[0].DaGuiMail);
        Assert.Contains("hr@congty.example", email.DaGui);
    }

    [Fact]
    public async Task GuiMailTheoMau_VaiTroKhongHopLe_403()
    {
        var db = TestSupport.TaoDb();
        var service = TaoService(db, new FakeCurrentUser { VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GuiMailTheoMauAsync(new GuiMailTheoMauRequest
        {
            MaMau = "ThuCamOnDn",
            EmailNhan = "hr@congty.example",
            TieuDe = "Cảm ơn",
            NoiDung = "Nội dung"
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // Helper
    // -------------------------------------------------------------------
    private static ThongBaoService TaoService(AppDbContext db, ICurrentUser currentUser)
        => new(db, currentUser, new FakeThongBaoNotifier());

    private static ThongBao TaoThongBao(string maNguoiDung, string tieuDe) => new()
    {
        MaNguoiDung = maNguoiDung,
        LoaiSuKien = LoaiSuKienThongBao.HeThong,
        TieuDe = tieuDe,
        NoiDung = "Nội dung"
    };
}

internal sealed class FakeEmailSenderThatBai : IEmailSender
{
    public Task<bool> GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}
