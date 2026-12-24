using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;
using Ojt.Infrastructure.Audit;
using Ojt.Infrastructure.Users;

namespace Ojt.UnitTests;

public class UserServiceTests
{
    private static UserService TaoService(Application.Common.IAppDbContext db, ICurrentUser? currentUser = null)
    {
        var config = TestSupport.TaoConfig();
        var cu = currentUser ?? new FakeCurrentUser { VaiTro = VaiTro.Admin };
        return new UserService(db, cu, new AuditLogger(db), config);
    }

    private static TaoNguoiDungRequest YeuCauSinhVien(string email = "sv999@sv.ute.udn.vn", string mssv = "2112345") => new()
    {
        HoTen = "Sinh Viên Mới",
        Email = email,
        VaiTro = VaiTro.SinhVien,
        HoSo = new HoSoRequest
        {
            MaSoSinhVien = mssv,
            Lop = "21CNTT1",
            Khoa = "Khoa Công nghệ số",
            NganhHoc = "Công nghệ thông tin"
        }
    };

    private static TaoNguoiDungRequest YeuCauGiangVien(string email = "gv999@ute.udn.vn") => new()
    {
        HoTen = "Giảng Viên Mới",
        Email = email,
        VaiTro = VaiTro.GiangVien,
        VaiTroPhu = VaiTro.TrungBoMon,
        HoSo = new HoSoRequest
        {
            MaSoGiangVien = "GV999",
            HocVi = "Thạc sĩ",
            BoMon = "Công nghệ thông tin",
            ChuyenMon = "Công nghệ thông tin",
            ChucVu = "Phó Trưởng Bộ môn Công nghệ thông tin",
            SoSinhVienToiDa = 10
        }
    };

    [Fact]
    public async Task TaoGiangVien_KiemNhiem_LuuVaiTroPhuVaChucVu()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ketQua = await service.TaoAsync(YeuCauGiangVien());

        Assert.Equal(VaiTro.TrungBoMon, ketQua.VaiTroPhu);

        var nguoiDung = await db.NguoiDungs.FindAsync(ketQua.MaNguoiDung);
        Assert.Equal(VaiTro.TrungBoMon, nguoiDung!.VaiTroPhu);

        var giangVien = await db.GiangViens.FirstOrDefaultAsync(g => g.MaNguoiDung == ketQua.MaNguoiDung);
        Assert.NotNull(giangVien);
        Assert.Equal("Phó Trưởng Bộ môn Công nghệ thông tin", giangVien!.ChucVu);
    }

    [Fact]
    public async Task TaoSinhVien_GanVaiTroPhu_TraVe422()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var yeuCau = YeuCauSinhVien();
        yeuCau.VaiTroPhu = VaiTro.TrungBoMon;

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(yeuCau));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task TaoGiangVien_VaiTroPhuKhongPhaiLanhDao_TraVe422()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var yeuCau = YeuCauGiangVien();
        yeuCau.VaiTroPhu = VaiTro.GiaoVu;

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(yeuCau));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task TaoSinhVien_ThanhCong_TaoKemHoSoVaMatKhauMacDinh()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ketQua = await service.TaoAsync(YeuCauSinhVien());

        Assert.False(ketQua.PhaiDoiMatKhau);
        Assert.Equal("Abc123456@", ketQua.MatKhauBanDau);

        var sinhVien = await db.SinhViens.FirstOrDefaultAsync(s => s.MaNguoiDung == ketQua.MaNguoiDung);
        Assert.NotNull(sinhVien);
        Assert.Equal("2112345", sinhVien!.MaSoSinhVien);

        // Mật khẩu phải được hash, không lưu plaintext
        var nguoiDung = await db.NguoiDungs.FindAsync(ketQua.MaNguoiDung);
        Assert.NotEqual("Abc123456@", nguoiDung!.MatKhauHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Abc123456@", nguoiDung.MatKhauHash));

        // Có ghi audit log THEM
        Assert.True(await db.NhatKyHeThongs.AnyAsync(l => l.HanhDong == HanhDong.Them));
    }

    [Fact]
    public async Task DatLaiMatKhau_VeMacDinh_TatBatDoiMatKhau()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(YeuCauSinhVien());

        var truoc = await db.NguoiDungs.FindAsync(tao.MaNguoiDung);
        truoc!.MatKhauHash = BCrypt.Net.BCrypt.HashPassword("MatKhauKhac123@");
        truoc.PhaiDoiMatKhau = true;
        await db.SaveChangesAsync();

        var ketQua = await service.DatLaiMatKhauAsync(tao.MaNguoiDung);

        Assert.Equal("Abc123456@", ketQua.MatKhauBanDau);
        Assert.False(ketQua.PhaiDoiMatKhau);

        var sau = await db.NguoiDungs.FindAsync(tao.MaNguoiDung);
        Assert.True(BCrypt.Net.BCrypt.Verify("Abc123456@", sau!.MatKhauHash));

        var nhatKy = await db.NhatKyHeThongs.ToListAsync();
        Assert.Contains(nhatKy, l => l.MoTa == "Đặt lại mật khẩu về mặc định" && l.TenBang == TenBang.NguoiDung);
    }

    [Fact]
    public async Task TaoSinhVien_EmailSaiDomain_TraVe422()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaoAsync(YeuCauSinhVien(email: "sinhvien@gmail.com")));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Tao_EmailTrung_TraVe409()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db, email: "sv999@sv.ute.udn.vn");
        var service = TaoService(db);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(YeuCauSinhVien()));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("Email", ex.Message);
    }

    [Fact]
    public async Task Tao_MaSoSinhVienTrung_TraVe409()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(YeuCauSinhVien());
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaoAsync(YeuCauSinhVien(email: "sv998@sv.ute.udn.vn")));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task KhoaTaiKhoan_ChuyenTrangThaiVaGhiAudit()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(YeuCauSinhVien());

        await service.KhoaAsync(tao.MaNguoiDung, new KhoaTaiKhoanRequest { LyDo = "Vi phạm nội quy" });

        var nguoiDung = await db.NguoiDungs.FindAsync(tao.MaNguoiDung);
        Assert.Equal(TrangThaiNguoiDung.DaKhoa, nguoiDung!.TrangThai);
        Assert.Equal("Vi phạm nội quy", nguoiDung.LyDoKhoa);
        Assert.True(await db.NhatKyHeThongs.AnyAsync(l => l.MoTa == "Khóa tài khoản"));

        // Khóa lần 2 -> 409
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.KhoaAsync(tao.MaNguoiDung, new KhoaTaiKhoanRequest { LyDo = "Khóa lại" }));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task XoaMem_TaiKhoanKhongConTrongDanhSach()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(YeuCauSinhVien());

        await service.XoaAsync(tao.MaNguoiDung);

        var danhSach = await service.DanhSachAsync(new NguoiDungQuery());
        Assert.DoesNotContain(danhSach.Items, x => x.MaNguoiDung == tao.MaNguoiDung);
    }

    [Fact]
    public async Task DanhSach_LocTheoVaiTro_TraVeDungSoLuong()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(YeuCauSinhVien());
        await TestSupport.ThemNguoiDungAsync(db, email: "gv999@gv.ute.udn.vn", vaiTro: VaiTro.GiangVien);

        var ketQua = await service.DanhSachAsync(new NguoiDungQuery { VaiTro = VaiTro.GiangVien });

        Assert.Single(ketQua.Items);
        Assert.Equal(VaiTro.GiangVien, ketQua.Items[0].VaiTro);
    }

    [Fact]
    public async Task DanhSach_PageSizeVuotGioiHan_ClampVe200()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ketQua = await service.DanhSachAsync(new NguoiDungQuery { PageSize = 500 });

        Assert.Equal(200, ketQua.PageSize);
    }

    [Fact]
    public async Task DanhSach_GiaoVu_TraVeMaSoCanBoTrongHoSo()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giáo Vụ Mới",
            Email = "giaovu-moi@ute.udn.vn",
            VaiTro = VaiTro.GiaoVu,
            HoSo = new HoSoRequest { MaSoCanBo = "GVU999", BoPhan = "Khoa CNTT", ChucVu = "Giáo vụ" }
        });

        var ketQua = await service.DanhSachAsync(new NguoiDungQuery { TuKhoa = "giaovu-moi" });

        var item = Assert.Single(ketQua.Items);
        Assert.Equal("GVU999", item.HoSo?.MaSoCanBo);
    }

    [Fact]
    public async Task Sua_GiangVien_CapNhatDuocMaSoTuEmailSangMaThat()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var tao = await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Tạm",
            Email = "gv-tam@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { MaSoGiangVien = "GVTAM", HocVi = "Thạc sĩ" }
        });

        await service.SuaAsync(tao.MaNguoiDung, new SuaNguoiDungRequest
        {
            HoTen = "Giảng Viên Tạm",
            HoSo = new HoSoRequest { MaSoGiangVien = "GV999", HocVi = "Tiến sĩ" }
        });

        var giangVien = await db.GiangViens.SingleAsync(g => g.MaNguoiDung == tao.MaNguoiDung);
        Assert.Equal("GV999", giangVien.MaSoGiangVien);
        Assert.Equal("Tiến sĩ", giangVien.HocVi);
    }

    [Fact]
    public async Task Sua_MaSoGiangVienTrung_BaoLoi409()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Một",
            Email = "gv-mot@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { MaSoGiangVien = "GV001X" }
        });
        var hai = await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Hai",
            Email = "gv-hai@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { MaSoGiangVien = "GV002X" }
        });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.SuaAsync(hai.MaNguoiDung, new SuaNguoiDungRequest
        {
            HoTen = "Giảng Viên Hai",
            HoSo = new HoSoRequest { MaSoGiangVien = "GV001X" }
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Sua_AdminDoiVaiTroChinhSangLanhDaoKhoa_XoaVaiTroPhu()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var tao = await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Cô Lệ Test",
            Email = "le-test@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            VaiTroPhu = "TrungBoMon",
            HoSo = new HoSoRequest { MaSoGiangVien = "GVLE01" }
        });

        var kq = await service.SuaAsync(tao.MaNguoiDung, new SuaNguoiDungRequest
        {
            HoTen = "Cô Lệ Test",
            VaiTro = VaiTro.LanhDaoKhoa
        });

        Assert.Equal(VaiTro.LanhDaoKhoa, kq.VaiTro);
        Assert.True(string.IsNullOrEmpty(kq.VaiTroPhu));
    }

    [Fact]
    public async Task Sua_GiaoVuDoiVaiTroChinh_BiCam403()
    {
        await using var db = TestSupport.TaoDb();
        var tao = await TaoService(db).TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Test",
            Email = "gv-test2@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { MaSoGiangVien = "GVTEST2" }
        });

        var giaoVu = TaoService(db, new FakeCurrentUser { VaiTro = VaiTro.GiaoVu });
        var ex = await Assert.ThrowsAsync<AppException>(() => giaoVu.SuaAsync(tao.MaNguoiDung, new SuaNguoiDungRequest
        {
            HoTen = "Giảng Viên Test",
            VaiTro = VaiTro.LanhDaoKhoa
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Sua_AdminDoiSangSinhVien_BiCam422()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);
        var tao = await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Test",
            Email = "gv-test3@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { MaSoGiangVien = "GVTEST3" }
        });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.SuaAsync(tao.MaNguoiDung, new SuaNguoiDungRequest
        {
            HoTen = "Giảng Viên Test",
            VaiTro = VaiTro.SinhVien
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    // ---------------------------------------------------------------------
    // P1.7 — import tài khoản hàng loạt (file Excel)
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Import_HopLe_TaoDayDuVaGhiLanImport()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var request = new ImportNguoiDungRequest
        {
            TenFile = "danh-sach-sinh-vien.xlsx",
            DanhSach = new List<TaoNguoiDungRequest>
            {
                YeuCauSinhVien("sv901@sv.ute.udn.vn", "2112901"),
                YeuCauSinhVien("sv902@sv.ute.udn.vn", "2112902")
            }
        };

        var ketQua = await service.ImportAsync(request);

        Assert.Equal(2, ketQua.TongSoDong);
        Assert.Equal(2, ketQua.ThanhCong);
        Assert.Equal(0, ketQua.ThatBai);
        Assert.Empty(ketQua.Loi);
        Assert.False(string.IsNullOrWhiteSpace(ketQua.MaLanImport));

        var lanImport = await db.LanImports.SingleAsync(l => l.Id == ketQua.MaLanImport);
        Assert.Equal("danh-sach-sinh-vien.xlsx", lanImport.TenFile);
        Assert.Equal("nguoi_dung", lanImport.LoaiDuLieu);
        Assert.Equal(2, lanImport.ThanhCong);

        Assert.Equal(2, await db.NguoiDungs.CountAsync(n => n.Email == "sv901@sv.ute.udn.vn" || n.Email == "sv902@sv.ute.udn.vn"));
        Assert.True(await db.NhatKyHeThongs.AnyAsync(l => l.TenBang == TenBang.LanImport));
    }

    [Fact]
    public async Task Import_CoDongLoi_VanTaoDongHopLeVaBaoLoiTheoDong()
    {
        await using var db = TestSupport.TaoDb();
        await TestSupport.ThemNguoiDungAsync(db, email: "dacap@sv.ute.udn.vn");
        var service = TaoService(db);

        var request = new ImportNguoiDungRequest
        {
            DanhSach = new List<TaoNguoiDungRequest>
            {
                YeuCauSinhVien("moi@sv.ute.udn.vn", "2112903"),
                YeuCauSinhVien("dacap@sv.ute.udn.vn", "2112904")
            }
        };

        var ketQua = await service.ImportAsync(request);

        Assert.Equal(1, ketQua.ThanhCong);
        Assert.Equal(1, ketQua.ThatBai);
        var loi = Assert.Single(ketQua.Loi);
        Assert.Contains("Dòng 2", loi);
        Assert.Contains("Email đã được sử dụng", loi);

        // Không truyền tên file thì dùng nhãn mặc định
        Assert.Equal("api-import", (await db.LanImports.SingleAsync()).TenFile);
    }

    [Fact]
    public async Task Import_ThieuMaSoSinhVien_BaoLoiDongTuongUng()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var thieuMaSo = YeuCauSinhVien("sv906@sv.ute.udn.vn");
        thieuMaSo.HoSo = new HoSoRequest();

        var ketQua = await service.ImportAsync(new ImportNguoiDungRequest
        {
            DanhSach = new List<TaoNguoiDungRequest> { thieuMaSo }
        });

        Assert.Equal(0, ketQua.ThanhCong);
        Assert.Equal(1, ketQua.ThatBai);
        Assert.Contains("Mã số sinh viên không được để trống", Assert.Single(ketQua.Loi));
        Assert.Empty(await db.NguoiDungs.ToListAsync());
    }

    [Fact]
    public async Task Import_CCCDTrungTaiKhoanDangHoatDong_BaoLoiDong()
    {
        await using var db = TestSupport.TaoDb();
        var daTao = await TaoService(db).TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Người Đã Có",
            Email = "dacap-cccd@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            Cccd = "001203009999",
            HoSo = new HoSoRequest { MaSoSinhVien = "2112999", Lop = "21CNTT1" }
        });
        Assert.NotNull(daTao);

        var trungCccd = YeuCauSinhVien("cccd-moi@sv.ute.udn.vn", "2112998");
        trungCccd.Cccd = "001203009999";

        var ketQua = await TaoService(db).ImportAsync(new ImportNguoiDungRequest
        {
            DanhSach = new List<TaoNguoiDungRequest> { trungCccd }
        });

        Assert.Equal(0, ketQua.ThanhCong);
        Assert.Equal(1, ketQua.ThatBai);
        Assert.Contains("CCCD đã được sử dụng", Assert.Single(ketQua.Loi));
    }

    [Fact]
    public async Task Import_CCCDThuocTaiKhoanDaXoa_CapLaiDuoc()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var cu = await service.TaoAsync(new TaoNguoiDungRequest
        {
            HoTen = "Người Bị Xoá",
            Email = "bi-xoa@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            Cccd = "001203008888",
            HoSo = new HoSoRequest { MaSoSinhVien = "2112888", Lop = "21CNTT1" }
        });
        await service.XoaAsync(cu.MaNguoiDung);

        var capLai = YeuCauSinhVien("cap-lai@sv.ute.udn.vn", "2112777");
        capLai.Cccd = "001203008888";

        var ketQua = await service.ImportAsync(new ImportNguoiDungRequest
        {
            TenFile = "cap-lai.xlsx",
            DanhSach = new List<TaoNguoiDungRequest> { capLai }
        });

        Assert.Equal(1, ketQua.ThanhCong);
        Assert.Equal(0, ketQua.ThatBai);
        Assert.True(await db.NguoiDungs.IgnoreQueryFilters().AnyAsync(n => n.Cccd == "001203008888" && !n.DaXoa));
    }

    [Fact]
    public async Task Import_BoQuaDaTonTai_GiuNguyenTaiKhoanGocVaTaoTaiKhoanMoi()
    {
        await using var db = TestSupport.TaoDb();
        var daCo = await TestSupport.ThemNguoiDungAsync(db, email: "goc@sv.ute.udn.vn");
        var service = TaoService(db);

        var ketQua = await service.ImportAsync(new ImportNguoiDungRequest
        {
            TenFile = "import-lai.xlsx",
            BoQuaDaTonTai = true,
            DanhSach = new List<TaoNguoiDungRequest>
            {
                YeuCauSinhVien("goc@sv.ute.udn.vn", "2112991"),
                YeuCauSinhVien("moi-sau-bo-qua@sv.ute.udn.vn", "2112992")
            }
        });

        Assert.Equal(2, ketQua.TongSoDong);
        Assert.Equal(1, ketQua.ThanhCong);
        Assert.Equal(1, ketQua.BoQua);
        Assert.Equal(0, ketQua.ThatBai);
        Assert.Single(ketQua.DaBoQua);

        // Tài khoản gốc không bị sửa hay tạo trùng.
        var goc = await db.NguoiDungs.SingleAsync(n => n.Email == "goc@sv.ute.udn.vn");
        Assert.Equal(daCo.Id, goc.Id);
        Assert.True(await db.NguoiDungs.AnyAsync(n => n.Email == "moi-sau-bo-qua@sv.ute.udn.vn"));
    }

    [Fact]
    public async Task Import_GiangVienEmailGocUte_TuSinhMaSoTuEmail()
    {
        await using var db = TestSupport.TaoDb();
        var service = TaoService(db);

        var ketQua = await service.ImportAsync(new ImportNguoiDungRequest
        {
            TenFile = "giang-vien-khoa.xlsx",
            DanhSach = new List<TaoNguoiDungRequest>
            {
                new()
                {
                    HoTen = "Hoàng Thị Mỹ Lệ",
                    Email = "htmle@ute.udn.vn",
                    VaiTro = VaiTro.GiangVien,
                    HoSo = new HoSoRequest { HocVi = "Tiến sĩ", BoMon = "Công nghệ thông tin" }
                },
                new()
                {
                    HoTen = "Phạm Quỳnh Nhi",
                    Email = "pqnhi@ute.udn.vn",
                    VaiTro = VaiTro.GiaoVu,
                    HoSo = new HoSoRequest { BoPhan = "Khoa Công nghệ số", ChucVu = "Giáo vụ" }
                }
            }
        });

        Assert.Equal(2, ketQua.ThanhCong);
        Assert.Equal(0, ketQua.ThatBai);
        Assert.Equal("HTMLE", (await db.GiangViens.SingleAsync()).MaSoGiangVien);
        Assert.Equal("PQNHI", (await db.GiaoVus.SingleAsync()).MaSoCanBo);
        Assert.True(await db.NguoiDungs.AnyAsync(n => n.Email == "htmle@ute.udn.vn" && n.VaiTro == VaiTro.GiangVien));
    }

    [Fact]
    public void Validator_TaoDonLe_ThieuMaSoGiangVien_VanBaoLoi()
    {
        var validator = new Application.Users.Validators.TaoNguoiDungRequestValidator();

        var ketQua = validator.Validate(new TaoNguoiDungRequest
        {
            HoTen = "Giảng Viên Chưa Mã",
            Email = "chua-ma@ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            HoSo = new HoSoRequest { HocVi = "Thạc sĩ" }
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName.Contains("maSoGiangVien"));
    }

    [Fact]
    public void ImportValidator_ThieuMaSoGiangVien_ChoPhepDeTuSinh()
    {
        var validator = new Application.Users.Validators.ImportNguoiDungRequestValidator();

        var ketQua = validator.Validate(new ImportNguoiDungRequest
        {
            DanhSach = new List<TaoNguoiDungRequest>
            {
                new()
                {
                    HoTen = "Giảng Viên Chưa Mã",
                    Email = "chua-ma@ute.udn.vn",
                    VaiTro = VaiTro.GiangVien,
                    HoSo = new HoSoRequest { HocVi = "Thạc sĩ" }
                }
            }
        });

        Assert.True(ketQua.IsValid);
    }

    [Fact]
    public void ImportValidator_ThieuEmail_TraVeLoi()
    {
        var validator = new Application.Users.Validators.ImportNguoiDungRequestValidator();

        var request = new ImportNguoiDungRequest
        {
            DanhSach = new List<TaoNguoiDungRequest>
            {
                new()
                {
                    HoTen = "Sinh Viên Không Email",
                    VaiTro = VaiTro.SinhVien,
                    HoSo = new HoSoRequest { MaSoSinhVien = "2112905" }
                }
            }
        };

        var ketQua = validator.Validate(request);

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName.Contains("Email"));
    }

    [Fact]
    public void ImportValidator_Vuot500Dong_TraVeLoi()
    {
        var validator = new Application.Users.Validators.ImportNguoiDungRequestValidator();
        var danhSach = Enumerable.Range(1, 501)
            .Select(i => YeuCauSinhVien($"sv{i}@sv.ute.udn.vn", $"2112{i:000}"))
            .ToList();

        var ketQua = validator.Validate(new ImportNguoiDungRequest { DanhSach = danhSach });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "DanhSach");
    }
}
