using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Companies.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Companies;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Gửi thư cho doanh nghiệp (2 kênh HeThong/MailCaNhan): quyền, template, trạng thái, lịch sử.</summary>
public class ThuDoanhNghiepServiceTests
{
    private sealed class BoiCanh
    {
        public required Ojt.Infrastructure.Data.AppDbContext Db { get; init; }
        public required DoanhNghiep DnCoEmail { get; init; }
        public required DoanhNghiep DnKhongEmail { get; init; }
        public required NguoiDung NguoiGui { get; init; }
        public required FakeAuditLogger Audit { get; init; }
    }

    private static NguoiDung TaoNguoiDung(string hoTen, string email, string vaiTro, string? vaiTroPhu = null) => new()
    {
        HoTen = hoTen,
        Email = email,
        VaiTro = vaiTro,
        VaiTroPhu = vaiTroPhu,
        TrangThai = TrangThaiNguoiDung.HoatDong,
        PhaiDoiMatKhau = false
    };

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var dnCoEmail = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty Thư",
            MaSoThue = "0311111111",
            EmailLienHe = "lienhe@congtythu.vn",
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        };
        var dnKhongEmail = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty Không Email",
            MaSoThue = "0322222222",
            EmailLienHe = null,
            TrangThai = TrangThaiDoanhNghiep.NgungHopTac
        };
        db.DoanhNghieps.AddRange(dnCoEmail, dnKhongEmail);

        var nguoiGui = TaoNguoiDung("Nguyễn Văn Trưởng", "tbm@ute.udn.vn", VaiTro.TrungBoMon);
        db.NguoiDungs.Add(nguoiGui);
        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            DnCoEmail = dnCoEmail,
            DnKhongEmail = dnKhongEmail,
            NguoiGui = nguoiGui,
            Audit = new FakeAuditLogger()
        };
    }

    private static ThuDoanhNghiepService TaoService(BoiCanh c, FakeCurrentUser user, IEmailSender email)
        => new(c.Db, user, c.Audit, email);

    private static FakeCurrentUser NguoiGui(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiGui.Id,
        VaiTro = VaiTro.TrungBoMon
    };

    private static GuiThuDoanhNghiepRequest Request(
        BoiCanh c, string kenh = KenhGuiThu.HeThong, string? emailDich = null) => new()
    {
        MaDoanhNghiep = c.DnCoEmail.Id,
        MauThu = MauThuDoanhNghiep.CamOnHopTac,
        TieuDe = "Cảm ơn hợp tác",
        NoiDung = "Nội dung thư cảm ơn.",
        EmailDich = emailDich,
        Kenh = kenh
    };

    [Fact]
    public async Task GuiHangLoat_MotCoEmailMotKhong_RenderTenRiengVaBaoLoiTungDn()
    {
        var c = await ChuanBiAsync();
        var email = new FakeEmailSender();
        var kq = await TaoService(c, NguoiGui(c), email).GuiHangLoatAsync(new GuiHangLoatThuDoanhNghiepRequest
        {
            MaDoanhNghips = new List<string> { c.DnCoEmail.Id, c.DnKhongEmail.Id, "khong-ton-tai" },
            MauThu = MauThuDoanhNghiep.CamOnHopTac,
            Kenh = KenhGuiThu.HeThong
        });

        Assert.Equal(3, kq.TongSo);
        Assert.Equal(1, kq.SoThanhCong);
        Assert.Equal(1, kq.SoDaGuiMail);
        Assert.Equal(2, kq.SoLoi);
        Assert.Single(email.DaGui);
        Assert.Equal("lienhe@congtythu.vn", email.DaGui[0]);
        var lichSu = await c.Db.LichSuThuDns.SingleAsync();
        Assert.Contains("Công ty Thư", lichSu.NoiDung);
        Assert.Contains(kq.KetQua, x => x.MaDoanhNghiep == c.DnKhongEmail.Id && !x.ThanhCong);
    }

    [Fact]
    public async Task GuiQuaHeThong_ThanhCong_LuuDaGuiVaSnapshotNguoiGui()
    {
        var c = await ChuanBiAsync();
        var email = new FakeEmailSender();

        var kq = await TaoService(c, NguoiGui(c), email).GuiAsync(Request(c));

        Assert.Equal(TrangThaiGuiThu.DaGui, kq.TrangThai);
        Assert.True(kq.DaGuiMail);
        Assert.Equal("lienhe@congtythu.vn", kq.EmailDich);
        Assert.Single(email.DaGui);

        var lichSu = await c.Db.LichSuThuDns.SingleAsync();
        Assert.Equal("Nguyễn Văn Trưởng", lichSu.TenNguoiGui);
        Assert.Equal("Trưởng bộ môn", lichSu.ChucVuNguoiGui);
        Assert.Equal(TrangThaiGuiThu.DaGui, lichSu.TrangThai);
    }

    [Fact]
    public async Task GuiQuaHeThong_SmtpFalse_VanLuuChuaGuiDuocMail()
    {
        var c = await ChuanBiAsync();

        var kq = await TaoService(c, NguoiGui(c), new FakeEmailSenderThatBai()).GuiAsync(Request(c));

        Assert.Equal(TrangThaiGuiThu.ChuaGuiDuocMail, kq.TrangThai);
        Assert.False(kq.DaGuiMail);
        Assert.Single(await c.Db.LichSuThuDns.ToListAsync());
    }

    [Fact]
    public async Task GuiKenhMailCaNhan_KhongGoiSender_TrangThaiDaMoSoanMail()
    {
        var c = await ChuanBiAsync();
        var email = new FakeEmailSender();

        var kq = await TaoService(c, NguoiGui(c), email)
            .GuiAsync(Request(c, kenh: KenhGuiThu.MailCaNhan));

        Assert.Equal(TrangThaiGuiThu.DaMoSoanMail, kq.TrangThai);
        Assert.False(kq.DaGuiMail);
        Assert.Empty(email.DaGui);
    }

    [Fact]
    public async Task GuiThu_CacVaiTroLanhDaoVaKiemNhiem_Duoc_GiaoVuVaSv_403()
    {
        var c = await ChuanBiAsync();
        var email = new FakeEmailSender();

        foreach (var vaiTro in new[] { VaiTro.LanhDaoKhoa, VaiTro.TrungKhoa, VaiTro.Admin })
        {
            var user = new FakeCurrentUser
            {
                MaNguoiDung = c.NguoiGui.Id,
                VaiTro = vaiTro
            };
            var kq = await TaoService(c, user, email).GuiAsync(Request(c));
            Assert.Equal(TrangThaiGuiThu.DaGui, kq.TrangThai);
        }

        var kiemNhiem = new FakeCurrentUser
        {
            MaNguoiDung = c.NguoiGui.Id,
            VaiTro = VaiTro.GiangVien,
            VaiTroPhu = VaiTro.TrungBoMon
        };
        var kqKiemNhiem = await TaoService(c, kiemNhiem, email).GuiAsync(Request(c));
        Assert.Equal(TrangThaiGuiThu.DaGui, kqKiemNhiem.TrangThai);

        var exGiaoVu = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.GiaoVu }, email).GuiAsync(Request(c)));
        Assert.Equal(403, exGiaoVu.StatusCode);

        var exSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.SinhVien }, email).GuiAsync(Request(c)));
        Assert.Equal(403, exSv.StatusCode);
    }

    [Fact]
    public async Task GuiThu_DnKhongCoEmailVaKhongNhapEmailDich_Tra422_CungEmailThiGuiDuoc()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, NguoiGui(c), new FakeEmailSender());
        var request = Request(c);
        request.MaDoanhNghiep = c.DnKhongEmail.Id;

        var ex = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(request));
        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("chưa có email", ex.Message);

        request.EmailDich = "hotro@congtykhongemail.vn";
        var kq = await service.GuiAsync(request);
        Assert.Equal(TrangThaiGuiThu.DaGui, kq.TrangThai);
    }

    [Fact]
    public async Task GuiThu_DnNgungHopTac_VanGuiDuoc()
    {
        var c = await ChuanBiAsync();
        var request = Request(c, emailDich: "lienhe@congtykhongemail.vn");
        request.MaDoanhNghiep = c.DnKhongEmail.Id;

        var kq = await TaoService(c, NguoiGui(c), new FakeEmailSender()).GuiAsync(request);

        Assert.Equal(TrangThaiGuiThu.DaGui, kq.TrangThai);
    }

    [Fact]
    public async Task LayMau_RenderDungTenDnVaTenNguoiGui()
    {
        var c = await ChuanBiAsync();

        var mau = await TaoService(c, NguoiGui(c), new FakeEmailSender())
            .LayMauAsync(c.DnCoEmail.Id);

        Assert.Equal(3, mau.DanhSachMau.Count);
        Assert.Equal("lienhe@congtythu.vn", mau.EmailDich);
        Assert.Null(mau.CanhBao);
        Assert.All(mau.DanhSachMau, m =>
        {
            Assert.Contains("Công ty Thư", m.NoiDung);
            Assert.Contains("Nguyễn Văn Trưởng", m.NoiDung);
            Assert.DoesNotContain("{TenDoanhNghiep}", m.NoiDung);
            Assert.DoesNotContain("{TenNguoiGui}", m.NoiDung);
        });
        Assert.Contains(mau.DanhSachMau, m => m.MaMau == MauThuDoanhNghiep.CamOnHopTac);
        Assert.Contains(mau.DanhSachMau, m => m.MaMau == MauThuDoanhNghiep.CamOnTiepNhanSV);
        Assert.Contains(mau.DanhSachMau, m => m.MaMau == MauThuDoanhNghiep.ThongBaoChung);
    }

    [Fact]
    public async Task LayMau_DnChuaCoEmail_TraCanhBaoVaEmailNull()
    {
        var c = await ChuanBiAsync();

        var mau = await TaoService(c, NguoiGui(c), new FakeEmailSender())
            .LayMauAsync(c.DnKhongEmail.Id);

        Assert.Null(mau.EmailDich);
        Assert.NotNull(mau.CanhBao);
        Assert.Equal(3, mau.DanhSachMau.Count);
    }

    [Fact]
    public async Task LichSu_ChiCuaDungDn_GiaoVuXemDuoc_Sv403()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, NguoiGui(c), new FakeEmailSender());
        await service.GuiAsync(Request(c));
        var requestKhac = Request(c);
        requestKhac.MaDoanhNghiep = c.DnKhongEmail.Id;
        requestKhac.EmailDich = "a@b.vn";
        await service.GuiAsync(requestKhac);

        var giaoVu = new FakeCurrentUser { VaiTro = VaiTro.GiaoVu };
        var lichSu = await TaoService(c, giaoVu, new FakeEmailSender()).LichSuAsync(c.DnCoEmail.Id);
        var row = Assert.Single(lichSu);
        Assert.Equal(c.DnCoEmail.Id, row.MaDoanhNghiep);

        var exSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.SinhVien }, new FakeEmailSender())
                .LichSuAsync(c.DnCoEmail.Id));
        Assert.Equal(403, exSv.StatusCode);
    }

    [Fact]
    public async Task GuiThu_TieuDeVaNoiDungQuaChuan_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, NguoiGui(c), new FakeEmailSender());

        var requestDai = Request(c);
        requestDai.TieuDe = new string('a', 256);
        var ex1 = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(requestDai));
        Assert.Equal(422, ex1.StatusCode);

        var requestNoiDungDai = Request(c);
        requestNoiDungDai.NoiDung = new string('a', 4001);
        var ex2 = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(requestNoiDungDai));
        Assert.Equal(422, ex2.StatusCode);

        var requestRong = Request(c);
        requestRong.TieuDe = " ";
        var ex3 = await Assert.ThrowsAsync<AppException>(() => service.GuiAsync(requestRong));
        Assert.Equal(422, ex3.StatusCode);

        Assert.Empty(await c.Db.LichSuThuDns.ToListAsync());
    }
}
