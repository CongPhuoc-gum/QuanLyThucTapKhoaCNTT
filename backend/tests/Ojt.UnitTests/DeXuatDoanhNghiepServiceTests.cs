using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.DeXuatDoanhNghiep;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Companies;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Kiểm thử Đợt 1: đề xuất doanh nghiệp, duyệt, tạo DN, cấp tài khoản, ngừng hợp tác, HR thêm nhân viên.</summary>
public class DeXuatDoanhNghiepServiceTests
{
    private sealed class BoiCanh
    {
        public required Ojt.Infrastructure.Data.AppDbContext Db { get; init; }
        public required NguoiDung NguoiDeXuat { get; init; }
        public required FakeAuditLogger Audit { get; init; }
        public required FakeThongBaoNotifier Notifier { get; init; }
        public required FakeEmailSender Email { get; init; }
    }

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var nguoiDeXuat = new NguoiDung
        {
            HoTen = "Giảng viên đề xuất",
            Email = "gv001@gv.ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDeXuat);
        db.GiangViens.Add(new GiangVien { MaNguoiDung = nguoiDeXuat.Id, MaSoGiangVien = "GV0001" });
        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            NguoiDeXuat = nguoiDeXuat,
            Audit = new FakeAuditLogger(),
            Notifier = new FakeThongBaoNotifier(),
            Email = new FakeEmailSender()
        };
    }

    private static FakeCurrentUser NguoiDeXuat(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDeXuat.Id,
        VaiTro = VaiTro.GiangVien
    };

    private static FakeCurrentUser GiaoVu() => new() { VaiTro = VaiTro.GiaoVu };
    private static FakeCurrentUser TruongBoMon() => new() { VaiTro = VaiTro.TrungBoMon };

    private static FakeCurrentUser GiaoVuKiemTruongBoMon() => new()
    {
        VaiTro = VaiTro.GiaoVu,
        VaiTroPhu = VaiTro.TrungBoMon
    };

    private static DeXuatDoanhNghiepService TaoService(BoiCanh c, ICurrentUser user)
        => new(c.Db, user, c.Audit, c.Notifier, c.Email, TestSupport.TaoConfig());

    private static DoanhNghiepService TaoDoanhNghiepService(BoiCanh c, FakeCurrentUser user)
        => new(c.Db, user, c.Audit, c.Email, c.Notifier, TestSupport.TaoConfig());

    private static TaoDeXuatDoanhNghiepRequest DeXuatRequest(
        string emailHr = "hr@congty.vn",
        string? emailMentor = "mentor@congty.vn",
        string maSoThue = "0312345678") => new()
    {
        TenDoanhNghiep = "Công ty Đề xuất",
        MaSoThue = maSoThue,
        DiaChi = "123 Đường A, Đà Nẵng",
        EmailLienHe = "lienhe@congty.vn",
        HoTenHr = "HR Công ty",
        EmailHr = emailHr,
        DienThoaiHr = "0901234567",
        HoTenMentor = "Mentor Công ty",
        EmailMentor = emailMentor,
        DienThoaiMentor = "0907654321",
        SoSvDuKien = 5
    };

    private static async Task<DeXuatDoanhNghiepResponse> TaoVaDuyetAsync(BoiCanh c, TaoDeXuatDoanhNghiepRequest? request = null)
    {
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(request ?? DeXuatRequest());
        return await TaoService(c, TruongBoMon()).DuyetAsync(deXuat.MaDeXuat);
    }

    // -------------------------------------------------------------------
    // Duyệt / từ chối đề xuất
    // -------------------------------------------------------------------
    [Fact]
    public async Task DuyetDeXuat_OK_GuiMailCamOnVaThongBaoNguoiDeXuat()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var kq = await TaoService(c, TruongBoMon()).DuyetAsync(deXuat.MaDeXuat);

        Assert.Equal(TrangThaiDeXuatDoanhNghiep.DaDuyet, kq.TrangThai);
        Assert.NotNull(kq.NgayDuyet);
        Assert.Contains("lienhe@congty.vn", c.Email.DaGui);
        Assert.Contains(c.Notifier.DaGui, x => x.MaNguoiDung == c.NguoiDeXuat.Id);
    }

    [Fact]
    public async Task DuyetDeXuat_LanHai_Tra409()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoVaDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).DuyetAsync(deXuat.MaDeXuat));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task TuChoiDeXuat_KhongCoLyDo_Tra422()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).TuChoiAsync(deXuat.MaDeXuat,
                new TuChoiDeXuatDoanhNghiepRequest { LyDo = "  " }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task DuyetDeXuat_GiaoVu_Tra403()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, GiaoVu()).DuyetAsync(deXuat.MaDeXuat));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DuyetDeXuat_GiaoVuKiemNhiemTruongBoMon_DuyetDuoc()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var kq = await TaoService(c, GiaoVuKiemTruongBoMon()).DuyetAsync(deXuat.MaDeXuat);

        Assert.Equal(TrangThaiDeXuatDoanhNghiep.DaDuyet, kq.TrangThai);
    }

    [Fact]
    public async Task DanhSach_SinhVien_Tra403_VaNguoiDeXuatChiThayCuaMinh()
    {
        var c = await ChuanBiAsync();
        await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var sv = new FakeCurrentUser { VaiTro = VaiTro.SinhVien };
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, sv).DanhSachAsync(new DeXuatDoanhNghiepQuery()));
        Assert.Equal(403, ex.StatusCode);

        var ds = await TaoService(c, NguoiDeXuat(c)).DanhSachAsync(new DeXuatDoanhNghiepQuery());
        Assert.Single(ds.Items);
        Assert.False(string.IsNullOrWhiteSpace(ds.Items[0].HoTenNguoiDeXuat));

        // Giảng viên khác xem chi tiết đề xuất của người khác → 404.
        var gvKhac = new FakeCurrentUser { VaiTro = VaiTro.GiangVien, MaNguoiDung = Guid.NewGuid().ToString() };
        var ex2 = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, gvKhac).ChiTietAsync(ds.Items[0].MaDeXuat));
        Assert.Equal(404, ex2.StatusCode);
    }

    // -------------------------------------------------------------------
    // Tạo doanh nghiệp từ đề xuất
    // -------------------------------------------------------------------
    [Fact]
    public async Task TaoDoanhNghiep_GiaoVu_Tra403()
    {
        var c = await ChuanBiAsync();
        var daDuyet = await TaoVaDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, GiaoVu()).TaoDoanhNghiepAsync(daDuyet.MaDeXuat));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task TaoDoanhNghiep_TuDeXuat_Moi_DangHopTacVaNguonGocDeXuat()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoVaDuyetAsync(c, DeXuatRequest(maSoThue: "0312 345-678"));

        var kq = await TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(deXuat.MaDeXuat);

        Assert.False(kq.Reused);
        var dn = await c.Db.DoanhNghieps.AsNoTracking().FirstAsync(d => d.Id == kq.MaDoanhNghiep);
        Assert.Equal(TrangThaiDoanhNghiep.DangHopTac, dn.TrangThai);
        Assert.Equal("DeXuat", dn.NguonGoc);
        Assert.Equal("0312345678", dn.MaSoThue);
    }

    [Fact]
    public async Task TaoDoanhNghiep_TrungMST_ReusedBanGhiCu()
    {
        var c = await ChuanBiAsync();
        var dnCu = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty Đã Có",
            MaSoThue = "0312345678",
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        };
        c.Db.DoanhNghieps.Add(dnCu);
        await c.Db.SaveChangesAsync();

        var deXuat = await TaoVaDuyetAsync(c, DeXuatRequest(maSoThue: "0312-345 678"));
        var kq = await TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(deXuat.MaDeXuat);

        Assert.True(kq.Reused);
        Assert.Equal(dnCu.Id, kq.MaDoanhNghiep);
        Assert.Equal(1, await c.Db.DoanhNghieps.CountAsync());
    }

    [Fact]
    public async Task TaoDoanhNghiep_ChuaDuyet_Tra409_VaTaoLanHai_Tra409()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoService(c, NguoiDeXuat(c)).TaoAsync(DeXuatRequest());

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(deXuat.MaDeXuat));
        Assert.Equal(409, ex.StatusCode);

        var daDuyet = await TaoService(c, TruongBoMon()).DuyetAsync(deXuat.MaDeXuat);
        await TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(daDuyet.MaDeXuat);

        var ex2 = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(daDuyet.MaDeXuat));
        Assert.Equal(409, ex2.StatusCode);
    }

    // -------------------------------------------------------------------
    // Cấp tài khoản HR/Mentor
    // -------------------------------------------------------------------
    private static async Task<(BoiCanh C, DeXuatDoanhNghiepResponse DeXuat)> ChuanBiDaTaoDnAsync(
        TaoDeXuatDoanhNghiepRequest? request = null)
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoVaDuyetAsync(c, request);
        await TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(deXuat.MaDeXuat);
        return (c, deXuat);
    }

    [Fact]
    public async Task CapTaiKhoan_HaiNguoiKhacEmail_TaoHaiTaiKhoanVaHaiMailRieng()
    {
        var (c, deXuat) = await ChuanBiDaTaoDnAsync();
        c.Email.DaGui.Clear();

        var kq = await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);

        Assert.Equal(2, kq.TaiKhoanDaTao.Count);
        Assert.Equal("Abc123456@", kq.MatKhauBanDau);
        Assert.Contains(kq.TaiKhoanDaTao, t => t.VaiTroNoiBo == VaiTroNoiBo.Hr && t.DaGuiMail);
        Assert.Contains(kq.TaiKhoanDaTao, t => t.VaiTroNoiBo == VaiTroNoiBo.Mentor && t.DaGuiMail);
        Assert.Equal(2, c.Email.DaGui.Count);
        Assert.Contains("hr@congty.vn", c.Email.DaGui);
        Assert.Contains("mentor@congty.vn", c.Email.DaGui);

        var nhanViens = await c.Db.NhanVienDns.Include(n => n.NguoiDung).ToListAsync();
        Assert.Equal(2, nhanViens.Count);
        Assert.All(nhanViens, n => Assert.NotNull(n.NguoiDung!.MatKhauHash));
    }

    [Fact]
    public async Task CapTaiKhoanHangLoat_NhieuDn_ChayLaiKhongLoiVaBaoDaCoTaiKhoan()
    {
        var c = await ChuanBiAsync();
        var req1 = DeXuatRequest(emailHr: "hr1@dn1.vn", emailMentor: "mentor1@dn1.vn", maSoThue: "0311111001");
        var req2 = DeXuatRequest(emailHr: "hr2@dn2.vn", emailMentor: null, maSoThue: "0311111002");
        var dx1 = await TaoVaDuyetAsync(c, req1);
        var dx2 = await TaoVaDuyetAsync(c, req2);
        var svc = TaoService(c, TruongBoMon());
        var dn1 = (await svc.TaoDoanhNghiepAsync(dx1.MaDeXuat)).MaDoanhNghiep;
        var dn2 = (await svc.TaoDoanhNghiepAsync(dx2.MaDeXuat)).MaDoanhNghiep;

        var kq = await svc.CapTaiKhoanHangLoatAsync(new CapTaiKhoanHangLoatRequest
        {
            MaDoanhNghips = new List<string> { dn1, dn2 }
        });
        Assert.Equal(2, kq.TongSo);
        Assert.Equal(2, kq.SoDaCap);
        Assert.Equal("Abc123456@", kq.MatKhauBanDau);
        // DN1: HR + Mentor (2); DN2: HR + hồ sơ mentor chưa có email/mật khẩu (2).
        Assert.Equal(4, (await c.Db.NhanVienDns.ToListAsync()).Count);

        // Chạy lại lần 2: DN đã có tài khoản → 409 được gom thành «đã cấp», không ném lỗi.
        var kq2 = await svc.CapTaiKhoanHangLoatAsync(new CapTaiKhoanHangLoatRequest
        {
            MaDoanhNghips = new List<string> { dn1, dn2 }
        });
        Assert.Equal(0, kq2.SoDaCap);
        Assert.Equal(2, kq2.SoBoQua);
        Assert.Equal(0, kq2.SoLoi);
        Assert.All(kq2.KetQua, x => Assert.Equal("DaCoTaiKhoan", x.TrangThai));
    }

    [Fact]
    public async Task Tao_KhongThongTinHrMentor_VanTaoDuoc()
    {
        var c = await ChuanBiAsync();
        var req = DeXuatRequest();
        req.HoTenHr = null;
        req.EmailHr = null;
        req.DienThoaiHr = null;
        req.HoTenMentor = null;
        req.EmailMentor = null;
        req.DienThoaiMentor = null;

        var kq = await TaoService(c, NguoiDeXuat(c)).TaoAsync(req);

        Assert.Equal(TrangThaiDeXuatDoanhNghiep.ChoDuyet, kq.TrangThai);
        Assert.Equal(string.Empty, kq.HoTenHr);
        Assert.Equal(string.Empty, kq.EmailHr);
    }

    [Fact]
    public async Task CapTaiKhoan_KhongThongTinHrMentor_KhongTaoTaiKhoan()
    {
        var req = DeXuatRequest();
        req.HoTenHr = null;
        req.EmailHr = null;
        req.HoTenMentor = null;
        req.EmailMentor = null;
        var (c, deXuat) = await ChuanBiDaTaoDnAsync(req);

        var kq = await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);

        Assert.Empty(kq.TaiKhoanDaTao);
        Assert.Contains("chưa có thông tin HR/Mentor", kq.CanhBao ?? string.Empty);
        Assert.Equal(0, await c.Db.NhanVienDns.CountAsync());
    }

    [Fact]
    public async Task CapNhatThongTinHrMentor_SauDuyet_BoSungMailDeCapTaiKhoan()
    {
        var req = DeXuatRequest();
        req.HoTenHr = null;
        req.EmailHr = null;
        req.HoTenMentor = null;
        req.EmailMentor = null;
        var (c, deXuat) = await ChuanBiDaTaoDnAsync(req);

        // Giáo vụ không được cập nhật thông tin HR/Mentor.
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, GiaoVu()).CapNhatThongTinHrMentorAsync(deXuat.MaDeXuat,
                new CapNhatThongTinHrMentorRequest { EmailHr = "hr@congty.vn" }));
        Assert.Equal(403, ex.StatusCode);

        // Trưởng bộ môn bổ sung thông tin sau khi đã tạo DN, rồi cấp tài khoản bình thường.
        var capNhat = await TaoService(c, TruongBoMon()).CapNhatThongTinHrMentorAsync(deXuat.MaDeXuat,
            new CapNhatThongTinHrMentorRequest
            {
                HoTenHr = "HR Bổ Sung",
                EmailHr = "hr@congty.vn",
                HoTenMentor = "Mentor Bổ Sung",
                EmailMentor = "mentor@congty.vn"
            });
        Assert.Equal("hr@congty.vn", capNhat.EmailHr);

        var kq = await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);
        Assert.Equal(2, kq.TaiKhoanDaTao.Count);
    }

    [Fact]
    public async Task CapTaiKhoan_CungEmail_ChiMotTaiKhoanCaHai()
    {
        var (c, deXuat) = await ChuanBiDaTaoDnAsync(
            DeXuatRequest(emailHr: "chung@congty.vn", emailMentor: "chung@congty.vn"));
        c.Email.DaGui.Clear();

        var kq = await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);

        var taiKhoan = Assert.Single(kq.TaiKhoanDaTao);
        Assert.Equal(VaiTroNoiBo.CaHai, taiKhoan.VaiTroNoiBo);
        Assert.Contains("HR và Mentor", kq.CanhBao ?? string.Empty);
        Assert.Single(c.Email.DaGui);
    }

    [Fact]
    public async Task CapTaiKhoan_MentorThieuEmail_TaoHoSoChuaDangNhap()
    {
        var (c, deXuat) = await ChuanBiDaTaoDnAsync(DeXuatRequest(emailMentor: null));
        c.Email.DaGui.Clear();

        var kq = await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);

        Assert.Contains("chưa có email", kq.CanhBao ?? string.Empty);
        Assert.Contains(kq.TaiKhoanDaTao, t => t.VaiTroNoiBo == VaiTroNoiBo.Hr && t.DaGuiMail);

        var mentor = await c.Db.NhanVienDns
            .Include(n => n.NguoiDung)
            .FirstAsync(n => n.VaiTroNoiBo == VaiTroNoiBo.Mentor);
        Assert.NotNull(mentor.NguoiDung);
        Assert.Null(mentor.NguoiDung!.MatKhauHash);
    }

    [Fact]
    public async Task CapTaiKhoan_EmailTrungTaiKhoanCu_Tra409NeuRoEmail()
    {
        var (c, deXuat) = await ChuanBiDaTaoDnAsync();
        c.Db.NguoiDungs.Add(new NguoiDung
        {
            HoTen = "Người dùng cũ",
            Email = "hr@congty.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        });
        await c.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("hr@congty.vn", ex.Message);
    }

    [Fact]
    public async Task CapTaiKhoan_ChuaTaoDoanhNghiep_Tra409_VaCapLanHai_Tra409()
    {
        var c = await ChuanBiAsync();
        var deXuat = await TaoVaDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat));
        Assert.Equal(409, ex.StatusCode);

        await TaoService(c, TruongBoMon()).TaoDoanhNghiepAsync(deXuat.MaDeXuat);
        await TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat);

        var ex2 = await Assert.ThrowsAsync<AppException>(() =>
            TaoService(c, TruongBoMon()).CapTaiKhoanAsync(deXuat.MaDeXuat));
        Assert.Equal(409, ex2.StatusCode);
        Assert.Contains("Đã cấp tài khoản", ex2.Message);
    }

    // -------------------------------------------------------------------
    // Ngừng hợp tác + HR tự thêm nhân viên
    // -------------------------------------------------------------------
    private static async Task<(BoiCanh C, DoanhNghiep Dn, NguoiDung Hr, NguoiDung Mentor)> ChuanBiDnCoNhanVienAsync()
    {
        var c = await ChuanBiAsync();
        var dn = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty Vận hành",
            MaSoThue = "0399999999",
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        };
        c.Db.DoanhNghieps.Add(dn);

        var hr = new NguoiDung
        {
            HoTen = "HR Vận hành",
            Email = "hr@vanthanh.vn",
            VaiTro = VaiTro.NhanVienDN,
            MatKhauHash = "hash",
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        var mentor = new NguoiDung
        {
            HoTen = "Mentor Vận hành",
            Email = "mentor@vanthanh.vn",
            VaiTro = VaiTro.NhanVienDN,
            MatKhauHash = "hash",
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.AddRange(hr, mentor);
        await c.Db.SaveChangesAsync();

        c.Db.NhanVienDns.AddRange(
            new NhanVienDn { MaDoanhNghiep = dn.Id, MaNguoiDung = hr.Id, VaiTroNoiBo = VaiTroNoiBo.Hr },
            new NhanVienDn { MaDoanhNghiep = dn.Id, MaNguoiDung = mentor.Id, VaiTroNoiBo = VaiTroNoiBo.Mentor });
        await c.Db.SaveChangesAsync();

        return (c, dn, hr, mentor);
    }

    private static FakeCurrentUser NguoiDungDn(NguoiDung nguoiDung) => new()
    {
        MaNguoiDung = nguoiDung.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    [Fact]
    public async Task NgungHopTac_ConPhienDangThucTap_Tra409()
    {
        var (c, dn, _, _) = await ChuanBiDnCoNhanVienAsync();
        c.Db.PhienOjts.Add(new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = "sv-1",
            MaDoanhNghiep = dn.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        });
        await c.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDoanhNghiepService(c, TruongBoMon()).NgungHopTacAsync(dn.Id));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task NgungHopTac_HetPhien_KhoaToanBoNhanVien()
    {
        var (c, dn, hr, mentor) = await ChuanBiDnCoNhanVienAsync();
        c.Db.PhienOjts.Add(new PhienOjt
        {
            MaDot = "dot-1",
            MaSinhVien = "sv-1",
            MaDoanhNghiep = dn.Id,
            TrangThai = TrangThaiPhienOjt.DaHoanThanh
        });
        await c.Db.SaveChangesAsync();

        await TaoDoanhNghiepService(c, TruongBoMon()).NgungHopTacAsync(dn.Id);

        var dnSau = await c.Db.DoanhNghieps.AsNoTracking().FirstAsync(d => d.Id == dn.Id);
        Assert.Equal(TrangThaiDoanhNghiep.NgungHopTac, dnSau.TrangThai);
        Assert.NotNull(dnSau.NgayKetThucHopTac);

        foreach (var ma in new[] { hr.Id, mentor.Id })
        {
            var nguoiDung = await c.Db.NguoiDungs.AsNoTracking().FirstAsync(n => n.Id == ma);
            Assert.Equal(TrangThaiNguoiDung.DaKhoa, nguoiDung.TrangThai);
        }
    }

    [Fact]
    public async Task ThemNhanVien_HrCuaDn_TaoDuocTaiKhoanVaGuiMail()
    {
        var (c, dn, hr, _) = await ChuanBiDnCoNhanVienAsync();

        var kq = await TaoDoanhNghiepService(c, NguoiDungDn(hr)).ThemNhanVienAsync(dn.Id,
            new ThemNhanVienDnRequest
            {
                HoTen = "Nhân viên mới",
                Email = "moi@vanthanh.vn",
                VaiTroNoiBo = VaiTroNoiBo.Mentor
            });

        Assert.Equal("moi@vanthanh.vn", kq.Email);
        Assert.Equal("Abc123456@", kq.MatKhauBanDau);
        Assert.True(kq.DaGuiMail);
        Assert.Contains("moi@vanthanh.vn", c.Email.DaGui);
    }

    [Fact]
    public async Task ThemNhanVien_MentorThuan_Tra403()
    {
        var (c, dn, _, mentor) = await ChuanBiDnCoNhanVienAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDoanhNghiepService(c, NguoiDungDn(mentor)).ThemNhanVienAsync(dn.Id,
                new ThemNhanVienDnRequest { HoTen = "X", Email = "x@vanthanh.vn", VaiTroNoiBo = VaiTroNoiBo.Hr }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task ThemNhanVien_DnKhac_Tra404()
    {
        var (c, dn, hr, _) = await ChuanBiDnCoNhanVienAsync();

        var dnKhac = new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty Khác",
            MaSoThue = "0388888888",
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        };
        c.Db.DoanhNghieps.Add(dnKhac);
        await c.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDoanhNghiepService(c, NguoiDungDn(hr)).ThemNhanVienAsync(dnKhac.Id,
                new ThemNhanVienDnRequest { HoTen = "X", Email = "x2@vanthanh.vn", VaiTroNoiBo = VaiTroNoiBo.Hr }));

        Assert.Equal(404, ex.StatusCode);
        Assert.NotEqual(dn.Id, dnKhac.Id);
    }
}
