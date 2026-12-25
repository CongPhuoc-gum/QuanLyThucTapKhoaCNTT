using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Recruitment;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Kiểm thử hồ sơ cá nhân (CV): sinh viên tạo nhiều hồ sơ và chọn khi ứng tuyển.</summary>
public class HoSoCaNhanServiceTests
{
    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required SinhVien SinhVien { get; init; }
        public required NguoiDung NguoiDung { get; init; }
        public required KyNang KyNang { get; init; }
    }

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var nguoiDung = new NguoiDung
        {
            HoTen = "Sinh viên CV",
            Email = "sv001@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDung);

        var sinhVien = new SinhVien
        {
            MaNguoiDung = nguoiDung.Id,
            MaSoSinhVien = "SV0001",
            Lop = "20TCLC1",
            NganhHoc = "Công nghệ phần mềm",
            NguoiDung = nguoiDung
        };
        db.SinhViens.Add(sinhVien);

        var danhMuc = new DanhMucKyNang { TenKyNang = "C# / .NET" };
        db.DanhMucKyNangs.Add(danhMuc);

        var kyNang = new KyNang
        {
            MaSinhVien = sinhVien.Id,
            MaDanhMucKyNang = danhMuc.Id,
            MucDo = 8
        };
        db.KyNangs.Add(kyNang);

        await db.SaveChangesAsync();

        return new BoiCanh { Db = db, SinhVien = sinhVien, NguoiDung = nguoiDung, KyNang = kyNang };
    }

    private static FakeCurrentUser SinhVien(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDung.Id,
        VaiTro = VaiTro.SinhVien
    };

    private static HoSoCaNhanService TaoService(BoiCanh c, ICurrentUser currentUser)
        => new(c.Db, currentUser, new FakeAuditLogger());

    private static LuuHoSoCaNhanRequest Request(BoiCanh c, string tieuDe = "CV Backend .NET") => new()
    {
        TieuDe = tieuDe,
        ViTriMongMuon = "Backend Intern",
        ThuGioiThieu = "Em yêu thích lập trình .NET.",
        MaKyNangs = new List<string> { c.KyNang.Id }
    };

    [Fact]
    public async Task Tao_HappyPath_LuuDungKyNang()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));

        var kq = await service.TaoAsync(Request(c));

        Assert.Equal("CV Backend .NET", kq.TieuDe);
        Assert.Equal("Backend Intern", kq.ViTriMongMuon);
        Assert.Single(kq.KyNangs);
        Assert.Equal(c.KyNang.Id, kq.KyNangs[0].MaKyNang);
        Assert.Equal(c.SinhVien.Id, kq.MaSinhVien);
    }

    private static HoSoCaNhanService TaoServiceVoiTrangHoSo(BoiCanh c, Func<string, Task<string>> taiTrang)
        => new(c.Db, SinhVien(c), new FakeAuditLogger(), null, taiTrang);

    [Fact]
    public async Task Tao_LinkHoSoNangLucSoHopLe_LuuVaTraVe()
    {
        var c = await ChuanBiAsync();
        // Trang ho so khop ho ten cua SV + thuoc truong UTE (khong hien MSSV).
        var service = TaoServiceVoiTrangHoSo(c, _ => Task.FromResult(
            "<html><body><h1>Sinh viên CV</h1><p>Trường Đại học Sư phạm Kỹ thuật - Đại học Đà Nẵng</p></body></html>"));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "https://sinhvientest.id.vn";

        var kq = await service.TaoAsync(req);

        Assert.Equal("https://sinhvientest.id.vn", kq.UrlHoSoNangLucSo);
    }

    [Fact]
    public async Task Tao_LinkHoSoCuaSinhVienKhac_Tra422SinhVienKhac()
    {
        var c = await ChuanBiAsync();
        c.SinhVien.MaSoSinhVien = "22115141122115";
        await c.Db.SaveChangesAsync();
        // Trang ho so co MSSV 14 so khac voi cua SV dang dang nhap.
        var service = TaoServiceVoiTrangHoSo(c, _ => Task.FromResult(
            "<html><body><h1>Nguyen Van A</h1><p>MSSV: 22115141122116</p><p>Trường Đại học Sư phạm Kỹ thuật - Đại học Đà Nẵng</p></body></html>"));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "https://nguoikhac.id.vn";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(req));

        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("sinh viên khác", ex.Message);
    }

    [Fact]
    public async Task Tao_LinkTrangTimKiemCvso_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "https://cvso.danhba.id.vn/cv";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(req));

        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("trang tìm kiếm", ex.Message);
    }

    [Fact]
    public async Task Tao_LinkHoSoTruongKhac_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoServiceVoiTrangHoSo(c, _ => Task.FromResult(
            "<html><body><h1>Sinh viên CV</h1><p>Trường Đại học Khánh Hòa</p></body></html>"));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "https://sinhvientest.id.vn";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(req));

        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("thuộc trường khác", ex.Message);
    }

    [Fact]
    public async Task Tao_LinkHoSoKhongTaiDuocTrang_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoServiceVoiTrangHoSo(c, _ => Task.FromException<string>(new HttpRequestException("off")));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "https://sinhvientest.id.vn";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(req));

        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("Không kiểm tra được", ex.Message);
    }

    [Fact]
    public async Task Tao_LinkHoSoNangLucSoSaiDinhDang_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var req = Request(c);
        req.UrlHoSoNangLucSo = "khong-phai-url";

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(req));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Tao_NhieuHoSo_ChoPhep()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));

        await service.TaoAsync(Request(c, "CV Backend"));
        await service.TaoAsync(Request(c, "CV Frontend"));

        var danhSach = await service.DanhSachAsync(new HoSoCaNhanQuery());

        Assert.Equal(2, danhSach.Count);
    }

    [Fact]
    public async Task Tao_KyNangCuaSinhVienKhac_Tra422()
    {
        var c = await ChuanBiAsync();

        var nguoiDungKhac = new NguoiDung
        {
            HoTen = "Sinh viên khác",
            Email = "sv002@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.Add(nguoiDungKhac);

        var svKhac = new SinhVien
        {
            MaNguoiDung = nguoiDungKhac.Id,
            MaSoSinhVien = "SV0002",
            NguoiDung = nguoiDungKhac
        };
        c.Db.SinhViens.Add(svKhac);
        await c.Db.SaveChangesAsync();

        var service = TaoService(c, new FakeCurrentUser { MaNguoiDung = nguoiDungKhac.Id, VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(Request(c)));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Tao_KhongPhaiSinhVien_Tra403()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(Request(c)));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Sua_HoSoCuaNguoiKhac_Tra404()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));

        var nguoiDungKhac = new NguoiDung
        {
            HoTen = "Sinh viên khác",
            Email = "sv002@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.Add(nguoiDungKhac);

        var svKhac = new SinhVien
        {
            MaNguoiDung = nguoiDungKhac.Id,
            MaSoSinhVien = "SV0002",
            NguoiDung = nguoiDungKhac
        };
        c.Db.SinhViens.Add(svKhac);
        await c.Db.SaveChangesAsync();

        var serviceKhac = TaoService(c, new FakeCurrentUser { MaNguoiDung = nguoiDungKhac.Id, VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            serviceKhac.SuaAsync(hoSo.MaHoSoCaNhan, Request(c, "Đổi trộm")));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Xoa_HoSoDaDungUngTuyen_Tra409()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));

        var bai = new BaiTuyenDung
        {
            MaDot = Guid.NewGuid().ToString(),
            TenViTri = "Backend Intern",
            SoLuong = 1,
            SoLuongConLai = 1,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet
        };
        c.Db.BaiTuyenDungs.Add(bai);

        c.Db.HoSoUngTuyens.Add(new HoSoUngTuyen
        {
            MaSinhVien = c.SinhVien.Id,
            MaBai = bai.Id,
            MaHoSoCaNhan = hoSo.MaHoSoCaNhan,
            TrangThai = TrangThaiHoSoUngTuyen.ChoDuyet
        });
        await c.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.XoaAsync(hoSo.MaHoSoCaNhan));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Xoa_HoSoChuaDung_XoaMem()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));

        await service.XoaAsync(hoSo.MaHoSoCaNhan);

        var conLai = await service.DanhSachAsync(new HoSoCaNhanQuery());
        Assert.Empty(conLai);

        var trongDb = await c.Db.HoSoCaNhans.IgnoreQueryFilters()
            .FirstAsync(h => h.Id == hoSo.MaHoSoCaNhan);
        Assert.True(trongDb.DaXoa);
    }

    [Fact]
    public async Task DanhSach_GiangVienXemCvCuaSinhVien()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        await service.TaoAsync(Request(c));

        var gv = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });
        var danhSach = await gv.DanhSachAsync(new HoSoCaNhanQuery { MaSinhVien = c.SinhVien.Id });

        Assert.Single(danhSach);
        Assert.Equal("Sinh viên CV", danhSach[0].HoTenSinhVien);
    }

    [Fact]
    public async Task TimSinhVien_GiangVien_TimTheoTuKhoa()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });

        var tatCa = await service.TimSinhVienAsync(null);
        Assert.Single(tatCa);

        var theoMssv = await service.TimSinhVienAsync("SV0001");
        Assert.Single(theoMssv);

        var khongKhop = await service.TimSinhVienAsync("khong-ton-tai");
        Assert.Empty(khongKhop);
    }

    [Fact]
    public async Task TimSinhVien_KhongCoQuyen_Tra403()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, new FakeCurrentUser { VaiTro = VaiTro.NhanVienDN });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TimSinhVienAsync(null));

        Assert.Equal(403, ex.StatusCode);
    }

    private static byte[] PdfBytes(string noiDung = "Noi dung CV")
        => new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }
            .Concat(System.Text.Encoding.UTF8.GetBytes(noiDung))
            .ToArray();

    [Fact]
    public async Task TaiFileCv_HappyPath_LuuFileVaTraMetadata()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));
        var file = PdfBytes();

        var kq = await service.TaiFileCvAsync(hoSo.MaHoSoCaNhan, "CV-Backend.pdf", "application/pdf", file);

        Assert.True(kq.CoFileCv);
        Assert.Equal("CV-Backend.pdf", kq.TenFileCv);
        Assert.Equal(file.Length, kq.KichThuocFileCv);

        var trongDb = await c.Db.HoSoCaNhans.AsNoTracking()
            .FirstAsync(h => h.Id == hoSo.MaHoSoCaNhan);
        Assert.Equal(file, trongDb.DuLieuFileCv);

        var taiVe = await service.LayFileCvAsync(hoSo.MaHoSoCaNhan);
        Assert.Equal(file, taiVe.DuLieu);
        Assert.Equal("CV-Backend.pdf", taiVe.TenFile);
    }

    [Fact]
    public async Task TaiFileCv_KhongPhaiPdf_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaiFileCvAsync(hoSo.MaHoSoCaNhan, "cv.pdf", "application/pdf", new byte[] { 1, 2, 3 }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task TaiFileCv_Qua4Mb_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));
        var quaLon = new byte[4 * 1024 * 1024 + 1];
        PdfBytes().CopyTo(quaLon, 0);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaiFileCvAsync(hoSo.MaHoSoCaNhan, "cv.pdf", "application/pdf", quaLon));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task LayFileCv_SinhVienKhac_Tra404()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));
        await service.TaiFileCvAsync(hoSo.MaHoSoCaNhan, "cv.pdf", "application/pdf", PdfBytes());

        var nguoiDungKhac = new NguoiDung
        {
            HoTen = "Sinh viên khác",
            Email = "sv002@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.Add(nguoiDungKhac);

        var svKhac = new SinhVien
        {
            MaNguoiDung = nguoiDungKhac.Id,
            MaSoSinhVien = "SV0002",
            NguoiDung = nguoiDungKhac
        };
        c.Db.SinhViens.Add(svKhac);
        await c.Db.SaveChangesAsync();

        var serviceKhac = TaoService(c, new FakeCurrentUser { MaNguoiDung = nguoiDungKhac.Id, VaiTro = VaiTro.SinhVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => serviceKhac.LayFileCvAsync(hoSo.MaHoSoCaNhan));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task XoaFileCv_XoaThanhCong()
    {
        var c = await ChuanBiAsync();
        var service = TaoService(c, SinhVien(c));
        var hoSo = await service.TaoAsync(Request(c));
        await service.TaiFileCvAsync(hoSo.MaHoSoCaNhan, "cv.pdf", "application/pdf", PdfBytes());

        await service.XoaFileCvAsync(hoSo.MaHoSoCaNhan);

        var trongDb = await c.Db.HoSoCaNhans.AsNoTracking()
            .FirstAsync(h => h.Id == hoSo.MaHoSoCaNhan);
        Assert.Null(trongDb.DuLieuFileCv);
        Assert.Null(trongDb.TenFileCv);
        Assert.Null(trongDb.KichThuocFileCv);
    }
}
