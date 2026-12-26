using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Internship.Validators;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử nghiệp vụ P3: phiên thực tập, nhật ký tuần (mentor duyệt/GV duyệt thay),
/// lịch & bài nộp nhiều phiên bản, tờ trình doanh nghiệp ngoài và hồ sơ sinh viên.
/// </summary>
public class InternshipServiceTests
{
    private const string MaDoanhNghiep = "eeeeeeee-0000-0000-0000-000000000001";
    private const string MaDoanhNghiepKhac = "eeeeeeee-0000-0000-0000-000000000002";
    private const string MaDanhMucKyNang = "90000000-0000-0000-0000-000000000001";

    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt Dot { get; init; }
        public required SinhVien SinhVien { get; init; }
        public required SinhVien SinhVienKhac { get; init; }
        public required GiangVien GiangVien { get; init; }
        public required NhanVienDn NhanVienDn { get; init; }
        public required DoanhNghiep DoanhNghiep { get; init; }

        public string MaDot => Dot.Id;
        public string MaSinhVien => SinhVien.Id;
        public string MaGiangVien => GiangVien.Id;
        public string MaNhanVien => NhanVienDn.Id;
    }

    private static async Task<BoiCanh> ChuanBiAsync()
    {
        var db = TestSupport.TaoDb();

        var dot = new DotOjt
        {
            TenDot = "Đợt thực tập test",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = TrangThaiDotOjt.DangDienRa
        };
        db.DotOjts.Add(dot);

        var doanhNghiep = new DoanhNghiep
        {
            Id = MaDoanhNghiep,
            TenDoanhNghiep = "Công ty Liên kết",
            MaSoThue = "0312345678",
            LoaiDoanhNghiep = LoaiDoanhNghiep.LienKet,
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        };
        db.DoanhNghieps.Add(doanhNghiep);

        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDoanhNghiepKhac,
            TenDoanhNghiep = "Công ty Khác",
            MaSoThue = "0312345679",
            LoaiDoanhNghiep = LoaiDoanhNghiep.LienKet,
            TrangThai = TrangThaiDoanhNghiep.DangHopTac
        });

        var nguoiDungSv = new NguoiDung
        {
            HoTen = "Sinh viên test",
            Email = "sv001@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDungSv);

        var sinhVien = new SinhVien
        {
            MaNguoiDung = nguoiDungSv.Id,
            MaSoSinhVien = "SV0001",
            Lop = "20TCLC1",
            NganhHoc = "Công nghệ phần mềm",
            NguoiDung = nguoiDungSv
        };
        db.SinhViens.Add(sinhVien);

        var nguoiDungSvKhac = new NguoiDung
        {
            HoTen = "Sinh viên khác",
            Email = "sv002@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDungSvKhac);

        var sinhVienKhac = new SinhVien
        {
            MaNguoiDung = nguoiDungSvKhac.Id,
            MaSoSinhVien = "SV0002",
            NguoiDung = nguoiDungSvKhac
        };
        db.SinhViens.Add(sinhVienKhac);

        var nguoiDungGv = new NguoiDung
        {
            HoTen = "Giảng viên test",
            Email = "gv001@gv.ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDungGv);

        var giangVien = new GiangVien
        {
            MaNguoiDung = nguoiDungGv.Id,
            MaSoGiangVien = "GV0001",
            NguoiDung = nguoiDungGv
        };
        db.GiangViens.Add(giangVien);

        var nguoiDungDn = new NguoiDung
        {
            HoTen = "Mentor test",
            Email = "mentor01@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDungDn);

        var nhanVienDn = new NhanVienDn
        {
            MaDoanhNghiep = MaDoanhNghiep,
            MaNguoiDung = nguoiDungDn.Id,
            NguoiDung = nguoiDungDn
        };
        db.NhanVienDns.Add(nhanVienDn);

        db.DanhMucKyNangs.Add(new DanhMucKyNang
        {
            Id = MaDanhMucKyNang,
            TenKyNang = "C# / .NET",
            NhomKyNang = "CongNghe",
            DangHoatDong = true
        });

        // SinhVien chinh da dang ky 1 hoc phan trong dot (dieu kien tao phien tu 24/12/2026);
        // SinhVienKhac co tinh chua dang ky de test chan 422.
        var hocPhanCtx = new HocPhan
        {
            TenHocPhan = "Học kỳ doanh nghiệp",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep
        };
        db.HocPhans.Add(hocPhanCtx);
        db.DangKyMons.Add(new DangKyMon
        {
            MaSinhVien = sinhVien.Id,
            MaHocPhan = hocPhanCtx.Id,
            MaDot = dot.Id,
            TrangThai = TrangThaiDangKyMon.DaDangKy
        });

        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            Dot = dot,
            SinhVien = sinhVien,
            SinhVienKhac = sinhVienKhac,
            GiangVien = giangVien,
            NhanVienDn = nhanVienDn,
            DoanhNghiep = doanhNghiep
        };
    }

    // -------------------------------------------------------------------
    // Người dùng giả cho từng vai trò
    // -------------------------------------------------------------------
    private static FakeCurrentUser NguoiDungSinhVien(BoiCanh c) => new()
    {
        MaNguoiDung = c.SinhVien.MaNguoiDung,
        VaiTro = VaiTro.SinhVien
    };

    private static FakeCurrentUser NguoiDungSinhVienKhac(BoiCanh c) => new()
    {
        MaNguoiDung = c.SinhVienKhac.MaNguoiDung,
        VaiTro = VaiTro.SinhVien
    };

    private static FakeCurrentUser NguoiDungGiangVien(BoiCanh c) => new()
    {
        MaNguoiDung = c.GiangVien.MaNguoiDung,
        VaiTro = VaiTro.GiangVien
    };

    private static FakeCurrentUser NguoiDungMentor(BoiCanh c) => new()
    {
        MaNguoiDung = c.NhanVienDn.MaNguoiDung,
        VaiTro = VaiTro.NhanVienDN
    };

    private static FakeCurrentUser GiaoVu() => new() { VaiTro = VaiTro.GiaoVu };

    /// <summary>Người duyệt tờ trình DN ngoài từ Đợt 0: Trưởng bộ môn (hoặc kiêm nhiệm).</summary>
    private static FakeCurrentUser NguoiDuyetToTrinh() => new() { VaiTro = VaiTro.TrungBoMon };

    private static FakeCurrentUser GiaoVuKiemTruongBoMon() => new()
    {
        VaiTro = VaiTro.GiaoVu,
        VaiTroPhu = VaiTro.TrungBoMon
    };

    // -------------------------------------------------------------------
    // Helper tạo service
    // -------------------------------------------------------------------
    private static readonly IConfiguration CauHinh = new ConfigurationBuilder().Build();

    private static PhienOjtService TaoPhienService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), CauHinh);

    private static NhatKyTuanService TaoNhatKyService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), new FakeThongBaoNotifier());

    private static LichBaoCaoService TaoLichService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    private static BaiNopService TaoBaiNopService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    private static ToTrinhDnNgoaiService TaoToTrinhService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    private static HoSoSinhVienService TaoHoSoService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    [Fact]
    public async Task CapNhatNganh_SinhVien_GanNganhVaHienThi()
    {
        var c = await ChuanBiAsync();
        var nganh = new Nganh { TenNganh = "Công nghệ số", TenKhoa = "Khoa Công nghệ số", ThuTu = 8 };
        c.Db.Nganhs.Add(nganh);
        await c.Db.SaveChangesAsync();

        var service = TaoHoSoService(c, NguoiDungSinhVien(c));
        var kq = await service.CapNhatNganhAsync(new CapNhatNganhRequest { MaNganh = nganh.Id });

        Assert.Equal(nganh.Id, kq.MaNganh);
        Assert.Equal("Công nghệ số", kq.TenNganh);
        Assert.Equal("Công nghệ số", kq.NganhHoc);

        var thongTin = await service.ThongTinSinhVienAsync();
        Assert.Equal(nganh.Id, thongTin.MaNganh);
        Assert.Equal("Công nghệ số", thongTin.TenNganh);
    }

    private static async Task<PhienOjtResponse> TaoPhienAsync(BoiCanh c, string? maGiangVien = null)
        => await TaoPhienService(c, GiaoVu()).TaoAsync(new TaoPhienOjtRequest
        {
            MaDot = c.MaDot,
            MaSinhVien = c.MaSinhVien,
            MaDoanhNghiep = MaDoanhNghiep,
            MaNhanVien = c.MaNhanVien,
            MaGiangVien = maGiangVien ?? c.MaGiangVien,
            ViTriThucTap = "Thực tập Backend"
        });

    [Fact]
    public async Task P31_TaoPhien_ChuaDangKyMonTrongDot_Tra422()
    {
        var c = await ChuanBiAsync();

        // SinhVienKhac chưa đăng ký học phần nào trong đợt → bị chặn 422.
        var ex = await Assert.ThrowsAsync<AppException>(() => TaoPhienService(c, GiaoVu()).TaoAsync(new TaoPhienOjtRequest
        {
            MaDot = c.MaDot,
            MaSinhVien = c.SinhVienKhac.Id,
            MaDoanhNghiep = MaDoanhNghiep,
            MaNhanVien = c.MaNhanVien,
            MaGiangVien = c.MaGiangVien,
            ViTriThucTap = "Thực tập Backend"
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task DanhSach_SvDaXoaMem_KhongBiDemThuaTotalItems()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c);

        // SV + tài khoản bị xoá mềm nhưng phiên vẫn còn: danh sách không được
        // đếm thừa phiên này vào TotalItems (lệch tổng khi join bên dưới).
        c.SinhVien.DaXoa = true;
        c.SinhVien.NguoiDung!.DaXoa = true;
        await c.Db.SaveChangesAsync();

        var kq = await TaoPhienService(c, GiaoVu()).DanhSachAsync(new PhienOjtQuery { Page = 1, PageSize = 100 });

        Assert.Equal(kq.Items.Count, kq.TotalItems);
        Assert.Empty(kq.Items);
    }

    private static async Task<LichBaoCaoResponse> TaoLichAsync(BoiCanh c, DateTime? hanNop = null)
        => await TaoLichService(c, NguoiDuyetToTrinh()).TaoAsync(new TaoLichBaoCaoRequest
        {
            MaDot = c.MaDot,
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo thực tập",
            HanNop = hanNop ?? DateTime.UtcNow.AddDays(7)
        });

    // ===================================================================
    // P3.1 — Phiên thực tập
    // ===================================================================

    [Fact]
    public async Task P31_TaoPhien_ThanhCong_GanGiangVienVaDungTrangThai()
    {
        var c = await ChuanBiAsync();

        var kq = await TaoPhienAsync(c);

        Assert.Equal(TrangThaiPhienOjt.DangThucTap, kq.TrangThai);
        Assert.Equal(c.MaGiangVien, kq.MaGiangVien);
        Assert.Equal(c.MaNhanVien, kq.MaNhanVien);
        // Đợt không còn thời gian thực tập chung — phiên lấy khung đợt khi request không truyền ngày.
        Assert.Equal(new DateOnly(2026, 9, 1), kq.NgayBatDau);
        Assert.Equal("SV0001", kq.MaSoSinhVien);
    }

    [Fact]
    public async Task P31_TaoPhien_LayTuNgayKhungDot()
    {
        var c = await ChuanBiAsync();

        // Đợt chỉ có khung học phần (NgayBatDau/NgayKetThuc) — không có thời gian thực tập chung.

        var kq = await TaoPhienAsync(c);

        Assert.Equal(new DateOnly(2026, 9, 1), kq.NgayBatDau);
        Assert.Equal(new DateOnly(2026, 12, 31), kq.NgayKetThuc);
    }

    private static async Task<PhienOjt> TaoPhienPhuAsync(BoiCanh c)
    {
        var phienPhu = new PhienOjt
        {
            MaDot = c.MaDot,
            MaSinhVien = c.MaSinhVien,
            MaDoanhNghiep = MaDoanhNghiep,
            MaNhanVien = c.MaNhanVien,
            MaGiangVien = c.MaGiangVien,
            TrangThai = TrangThaiPhienOjt.DangThucTap,
            LaPhienChinh = false
        };
        c.Db.PhienOjts.Add(phienPhu);
        await c.Db.SaveChangesAsync();
        return phienPhu;
    }

    [Fact]
    public async Task P31_DatPhienChinh_PhiensChinhConDangThucTap_Tra409()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c);
        var phienPhu = await TaoPhienPhuAsync(c);

        var loi = await Assert.ThrowsAsync<AppException>(() =>
            TaoPhienService(c, NguoiDuyetToTrinh()).DatPhienChinhAsync(phienPhu.Id));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P31_DatPhienChinh_PhiensChinhDaRut_PromoteThanhCongVaHaChinhCu()
    {
        var c = await ChuanBiAsync();
        var phienChinh = await TaoPhienAsync(c);
        var phienPhu = await TaoPhienPhuAsync(c);

        var chinhTracked = await c.Db.PhienOjts.FirstAsync(p => p.Id == phienChinh.MaPhien);
        chinhTracked.TrangThai = TrangThaiPhienOjt.Rut;
        await c.Db.SaveChangesAsync();

        var kq = await TaoPhienService(c, NguoiDuyetToTrinh()).DatPhienChinhAsync(phienPhu.Id);

        Assert.True(kq.LaPhienChinh);
        var chinhSau = await c.Db.PhienOjts.AsNoTracking().FirstAsync(p => p.Id == phienChinh.MaPhien);
        Assert.False(chinhSau.LaPhienChinh);
    }

    [Fact]
    public async Task P31_ImportPhien_TrungPhienChinh_BoQuaKhongTaoMoi()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c);

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c,
            new DongImportPhienOjt
            {
                Dong = 2,
                MaSoSinhVien = "SV0001",
                HoTenSinhVien = "Sinh viên test",
                TenDonVi = "Công ty Liên kết"
            }));

        Assert.Equal(1, kq.BoQua);
        Assert.Equal(0, kq.ThanhCong);
        Assert.Equal(1, await c.Db.PhienOjts.CountAsync(p => p.LaPhienChinh));
    }

    [Fact]
    public async Task P31_TaoPhien_TrungPhienChinh_Tra409_SauXoaMemTaoLaiDuoc()
    {
        var c = await ChuanBiAsync();
        var phienDau = await TaoPhienAsync(c);

        // Còn phiên chính đang hoạt động → chặn trùng (partial unique).
        var loi = await Assert.ThrowsAsync<AppException>(() => TaoPhienAsync(c));
        Assert.Equal(409, loi.StatusCode);
        Assert.Contains("phiên chính", loi.Message);

        // Đợt 2A: partial unique loại bản ghi đã xoá mềm → tạo lại phiên chính mới được.
        var phien = await c.Db.PhienOjts.FirstAsync(p => p.Id == phienDau.MaPhien);
        phien.DaXoa = true;
        await c.Db.SaveChangesAsync();

        var taoLai = await TaoPhienAsync(c);
        Assert.True(taoLai.LaPhienChinh);
        Assert.NotEqual(phienDau.MaPhien, taoLai.MaPhien);
    }

    [Fact]
    public async Task P31_TaoPhien_GiangVienVuotGioiHan_Tra409()
    {
        var c = await ChuanBiAsync();
        c.GiangVien.SoSinhVienToiDa = 1;
        await c.Db.SaveChangesAsync();

        await TaoPhienAsync(c);

        // SV khác cũng phải đã đăng ký môn trong đợt mới đi tới được bước kiểm tra tải GVHD.
        var hocPhan2 = new HocPhan { TenHocPhan = "Học kỳ doanh nghiệp", LoaiMon = LoaiHocPhan.HocKyDoanhNghiep };
        c.Db.HocPhans.Add(hocPhan2);
        c.Db.DangKyMons.Add(new DangKyMon
        {
            MaSinhVien = c.SinhVienKhac.Id,
            MaHocPhan = hocPhan2.Id,
            MaDot = c.MaDot,
            TrangThai = TrangThaiDangKyMon.DaDangKy
        });
        await c.Db.SaveChangesAsync();

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoPhienService(c, GiaoVu()).TaoAsync(new TaoPhienOjtRequest
        {
            MaDot = c.MaDot,
            MaSinhVien = c.SinhVienKhac.Id,
            MaDoanhNghiep = MaDoanhNghiep,
            MaGiangVien = c.MaGiangVien
        }));

        Assert.Equal(409, loi.StatusCode);
        Assert.Contains("1/1", loi.Message);
    }

    [Fact]
    public async Task P31_DoiTrangThai_SaiLuong_Tra409()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var service = TaoPhienService(c, GiaoVu());

        await service.DoiTrangThaiAsync(phien.MaPhien, new DoiTrangThaiPhienRequest
        {
            TrangThai = TrangThaiPhienOjt.Rut,
            LyDoNghi = "Chuyển hướng nghề nghiệp"
        });

        // Rút rồi thì không thể hoàn thành trực tiếp
        var loi = await Assert.ThrowsAsync<AppException>(() => service.DoiTrangThaiAsync(
            phien.MaPhien,
            new DoiTrangThaiPhienRequest { TrangThai = TrangThaiPhienOjt.DaHoanThanh }));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P31_DoiTrangThai_RutThieuLyDo_Tra422()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoPhienService(c, GiaoVu())
            .DoiTrangThaiAsync(phien.MaPhien, new DoiTrangThaiPhienRequest
            {
                TrangThai = TrangThaiPhienOjt.Ngung
            }));

        Assert.Equal(422, loi.StatusCode);
        Assert.NotNull(loi.Errors);
    }

    [Fact]
    public async Task P31_SinhVienKhacXemPhien_Tra404()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoPhienService(c, NguoiDungSinhVienKhac(c))
            .ChiTietAsync(phien.MaPhien));

        Assert.Equal(404, loi.StatusCode);
    }

    [Fact]
    public async Task P31_Validator_Phien_SaiNgay_TraLoi()
    {
        var validator = new TaoPhienOjtRequestValidator();

        var kq = await validator.ValidateAsync(new TaoPhienOjtRequest
        {
            MaDot = "dot",
            MaSinhVien = "sv",
            MaDoanhNghiep = "dn",
            NgayBatDau = new DateOnly(2026, 10, 1),
            NgayKetThuc = new DateOnly(2026, 9, 1)
        });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "ngayKetThuc");
    }

    // ===================================================================
    // P3.1 — Import phiên thực tập từ Excel (mẫu QĐ HKDN)
    // ===================================================================

    private static ImportPhienOjtRequest ImportRequest(BoiCanh c, params DongImportPhienOjt[] dong)
        => new()
        {
            MaDot = c.MaDot,
            TenFile = "qd-hkdn.xlsx",
            DanhSach = dong.ToList()
        };

    [Fact]
    public async Task P31_ImportPhienOjt_TaoTaiKhoanVaDoanhNghiepConThieu()
    {
        var c = await ChuanBiAsync();

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c,
            new DongImportPhienOjt
            {
                Dong = 2,
                Sheet = "Phan cong",
                HoTenSinhVien = "Sinh viên test",
                MaSoSinhVien = "SV0001",
                TenDonVi = "Công ty Liên kết",
                ThoiGianThucTap = "13/10/2026-12/01/2027",
                GiangVienHuongDan = "GV0001"
            },
            new DongImportPhienOjt
            {
                Dong = 3,
                Sheet = "Phan cong",
                HoTenSinhVien = "Sinh viên mới",
                MaSoSinhVien = "SV9999",
                TenDonVi = "Công ty Mới ABC",
                DiaChi = "1 Đường ABC, Đà Nẵng",
                GiangVienHuongDan = "Giảng viên test"
            }));

        Assert.Equal(2, kq.ThanhCong);
        Assert.Equal(0, kq.ThatBai);
        Assert.Equal(1, kq.TaiKhoanMoi);
        Assert.Equal(1, kq.DoanhNghiepMoi);
        Assert.Empty(kq.Loi);

        var nguoiDungMoi = await c.Db.NguoiDungs.SingleAsync(n => n.Email == "sv9999@sv.ute.udn.vn");
        Assert.Equal("Sinh viên mới", nguoiDungMoi.HoTen);
        Assert.Equal(VaiTro.SinhVien, nguoiDungMoi.VaiTro);
        Assert.False(nguoiDungMoi.PhaiDoiMatKhau);
        Assert.True(BCrypt.Net.BCrypt.Verify("Abc123456@", nguoiDungMoi.MatKhauHash));

        var doanhNghiepMoi = await c.Db.DoanhNghieps.SingleAsync(d => d.TenDoanhNghiep == "Công ty Mới ABC");
        Assert.StartsWith("TAM", doanhNghiepMoi.MaSoThue);
        Assert.Equal(15, doanhNghiepMoi.MaSoThue.Length);
        Assert.Equal("1 Đường ABC, Đà Nẵng", doanhNghiepMoi.DiaChiTruSo);

        var sinhVienMoi = await c.Db.SinhViens.SingleAsync(s => s.MaNguoiDung == nguoiDungMoi.Id);
        Assert.Equal("SV9999", sinhVienMoi.MaSoSinhVien);

        var phienMoi = await c.Db.PhienOjts.SingleAsync(p => p.MaSinhVien == sinhVienMoi.Id);
        Assert.Equal(doanhNghiepMoi.Id, phienMoi.MaDoanhNghiep);
        Assert.Equal(c.MaGiangVien, phienMoi.MaGiangVien);
        // Import không có cột Thời gian thực tập → phiên mới lấy khung đợt.
        Assert.Equal(new DateOnly(2026, 9, 1), phienMoi.NgayBatDau);
        Assert.Equal(new DateOnly(2026, 12, 31), phienMoi.NgayKetThuc);

        var phienCu = await c.Db.PhienOjts.SingleAsync(p => p.MaSinhVien == c.MaSinhVien);
        Assert.Equal(new DateOnly(2026, 10, 13), phienCu.NgayBatDau);
        Assert.Equal(new DateOnly(2027, 1, 12), phienCu.NgayKetThuc);
    }

    [Fact]
    public async Task P31_ImportPhienOjt_BoQuaSinhVienDaCoPhien()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c);

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c, new DongImportPhienOjt
        {
            Dong = 2,
            Sheet = "Phan cong",
            HoTenSinhVien = "Sinh viên test",
            MaSoSinhVien = "SV0001",
            TenDonVi = "Công ty Liên kết",
            GiangVienHuongDan = "GV0001"
        }));

        Assert.Equal(0, kq.ThanhCong);
        Assert.Equal(1, kq.BoQua);
        Assert.Single(kq.DaBoQua);
        Assert.Contains("đã có phiên thực tập", kq.DaBoQua[0]);
        Assert.Equal(1, await c.Db.PhienOjts.CountAsync());
    }

    [Fact]
    public async Task P31_ImportPhienOjt_DongLoiKhongChanDongKhac()
    {
        var c = await ChuanBiAsync();

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c,
            new DongImportPhienOjt
            {
                Dong = 2,
                Sheet = "Phan cong",
                HoTenSinhVien = "Thiếu mã sinh viên",
                TenDonVi = "Công ty Liên kết"
            },
            new DongImportPhienOjt
            {
                Dong = 3,
                Sheet = "Phan cong",
                HoTenSinhVien = "Sinh viên mới",
                MaSoSinhVien = "SV9999",
                TenDonVi = "Công ty Liên kết",
                GiangVienHuongDan = "GV0001"
            }));

        Assert.Equal(1, kq.ThanhCong);
        Assert.Equal(1, kq.ThatBai);
        Assert.Contains(kq.Loi, loi => loi.StartsWith("Dòng 2 (sheet Phan cong):") && loi.Contains("Mã số sinh viên"));
        Assert.Equal(1, await c.Db.PhienOjts.CountAsync());
        Assert.NotNull(await c.Db.NguoiDungs.SingleOrDefaultAsync(n => n.Email == "sv9999@sv.ute.udn.vn"));
    }

    [Fact]
    public async Task P31_ImportPhienOjt_GiangVienVuotGioiHan_BaoLoiDong()
    {
        var c = await ChuanBiAsync();
        c.GiangVien.SoSinhVienToiDa = 1;
        await c.Db.SaveChangesAsync();
        await TaoPhienAsync(c);

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c, new DongImportPhienOjt
        {
            Dong = 2,
            HoTenSinhVien = "Sinh viên khác",
            MaSoSinhVien = "SV0002",
            TenDonVi = "Công ty Liên kết",
            GiangVienHuongDan = "GV0001"
        }));

        Assert.Equal(0, kq.ThanhCong);
        Assert.Equal(1, kq.ThatBai);
        Assert.Contains(kq.Loi, loi => loi.Contains("1/1"));
        Assert.Equal(1, await c.Db.PhienOjts.CountAsync());
    }

    [Fact]
    public async Task P31_ImportPhienOjt_DungDoanhNghiepMacDinhKhiBoTrongDonVi()
    {
        var c = await ChuanBiAsync();

        var request = ImportRequest(c, new DongImportPhienOjt
        {
            Dong = 2,
            HoTenSinhVien = "Sinh viên mới",
            MaSoSinhVien = "SV9999",
            GiangVienHuongDan = "GV0001"
        });
        request.MaDoanhNghiepMacDinh = MaDoanhNghiep;

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(request);

        Assert.Equal(1, kq.ThanhCong);
        var sinhVienMoi = await c.Db.SinhViens.SingleAsync(s => s.MaSoSinhVien == "SV9999");
        var phien = await c.Db.PhienOjts.SingleAsync(p => p.MaSinhVien == sinhVienMoi.Id);
        Assert.Equal(MaDoanhNghiep, phien.MaDoanhNghiep);
    }

    [Fact]
    public async Task P31_ImportPhienOjt_TaoHoSoMentorKhongCapMatKhau()
    {
        var c = await ChuanBiAsync();

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(ImportRequest(c,
            new DongImportPhienOjt
            {
                Dong = 2,
                HoTenSinhVien = "Sinh viên test",
                MaSoSinhVien = "SV0001",
                TenDonVi = "Công ty Liên kết",
                TenNhanVienHuongDan = "Mentor mới",
                EmailNhanVienHuongDan = "mentor.moi@congty.vn",
                SoDienThoaiNhanVienHuongDan = "0905123456",
                GiangVienHuongDan = "GV0001"
            },
            new DongImportPhienOjt
            {
                Dong = 3,
                HoTenSinhVien = "Sinh viên khác",
                MaSoSinhVien = "SV0002",
                TenDonVi = "Công ty Liên kết",
                EmailNhanVienHuongDan = "mentor.moi@congty.vn",
                GiangVienHuongDan = "GV0001"
            }));

        Assert.Equal(2, kq.ThanhCong);
        Assert.Equal(1, kq.NhanVienMoi);
        Assert.Empty(kq.Loi);

        var nguoiDungMentor = await c.Db.NguoiDungs.SingleAsync(n => n.Email == "mentor.moi@congty.vn");
        Assert.Equal("Mentor mới", nguoiDungMentor.HoTen);
        Assert.Equal(VaiTro.NhanVienDN, nguoiDungMentor.VaiTro);
        Assert.Equal("0905123456", nguoiDungMentor.SoDienThoai);
        // Mentor chỉ là hồ sơ hướng dẫn: không có mật khẩu nên không đăng nhập được.
        Assert.Null(nguoiDungMentor.MatKhauHash);

        var nhanVien = await c.Db.NhanVienDns.SingleAsync(n => n.MaNguoiDung == nguoiDungMentor.Id);
        Assert.Equal(MaDoanhNghiep, nhanVien.MaDoanhNghiep);
        Assert.Equal(VaiTroNoiBo.Mentor, nhanVien.VaiTroNoiBo);

        var phiens = await c.Db.PhienOjts.ToListAsync();
        Assert.Equal(2, phiens.Count);
        Assert.All(phiens, p => Assert.Equal(nhanVien.Id, p.MaNhanVien));
    }

    [Fact]
    public async Task P31_ImportPhienOjt_ChiNhanSinhVienDaDangKy()
    {
        var c = await ChuanBiAsync();

        var hocPhan = new HocPhan
        {
            TenHocPhan = "Thực tập tốt nghiệp",
            LoaiMon = LoaiHocPhan.ThucTapTotNghiep
        };
        c.Db.HocPhans.Add(hocPhan);
        c.Db.DangKyMons.Add(new DangKyMon
        {
            MaSinhVien = c.MaSinhVien,
            MaHocPhan = hocPhan.Id,
            MaDot = c.MaDot,
            TrangThai = TrangThaiDangKyMon.DaDangKy
        });
        await c.Db.SaveChangesAsync();

        var request = ImportRequest(c,
            new DongImportPhienOjt
            {
                Dong = 2,
                HoTenSinhVien = "Sinh viên test",
                MaSoSinhVien = "SV0001",
                TenDonVi = "Công ty Liên kết",
                GiangVienHuongDan = "GV0001"
            },
            new DongImportPhienOjt
            {
                Dong = 3,
                HoTenSinhVien = "Sinh viên khác",
                MaSoSinhVien = "SV0002",
                TenDonVi = "Công ty Liên kết",
                GiangVienHuongDan = "GV0001"
            });
        request.ChiNhanSinhVienDaDangKy = true;

        var kq = await TaoPhienService(c, GiaoVu()).ImportAsync(request);

        Assert.Equal(1, kq.ThanhCong);
        Assert.Equal(1, kq.ThatBai);
        Assert.Contains(kq.Loi, loi => loi.Contains("SV0002") && loi.Contains("chưa đăng ký học phần"));
        Assert.Equal(1, await c.Db.PhienOjts.CountAsync());
    }

    // ===================================================================
    // P3.2 – P3.3 — Nhật ký tuần
    // ===================================================================

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task P32_Validator_TuanNgoaiKhoang_TraLoi(int tuan)
    {
        var validator = new TaoNhatKyTuanRequestValidator();

        var kq = await validator.ValidateAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = "phien",
            Tuan = tuan,
            NoiDungCongViec = "Làm việc"
        });

        Assert.False(kq.IsValid);
    }

    [Fact]
    public async Task P32_NopNhatKy_ThanhCong_VaTrungTuan_Tra409()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var service = TaoNhatKyService(c, NguoiDungSinhVien(c));

        var kq = await service.TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 1,
            NoiDungCongViec = "Tìm hiểu quy trình",
            ThanhTichDuoc = "Đọc xong tài liệu"
        });

        Assert.Equal(TrangThaiDuyetNhatKy.ChoDuyet, kq.TrangThaiDuyet);
        Assert.Equal("SV0001", kq.MaSoSinhVien);

        var loi = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 1,
            NoiDungCongViec = "Trùng tuần"
        }));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P32_SinhVienKhacNopNhatKy_Tra404()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoNhatKyService(c, NguoiDungSinhVienKhac(c))
            .TaoAsync(new TaoNhatKyTuanRequest
            {
                MaPhien = phien.MaPhien,
                Tuan = 1,
                NoiDungCongViec = "Chen ngang"
            }));

        Assert.Equal(404, loi.StatusCode);
    }

    [Fact]
    public async Task P32_NhatKy_UploadFileDinhKem_HopLeVaSaiMagicVaDaDuyet()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var sv = TaoNhatKyService(c, NguoiDungSinhVien(c));
        var nhatKy = await sv.TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 1,
            NoiDungCongViec = "Làm API kèm ảnh minh chứng"
        });
        var pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 minh chung nhat ky");

        var kq = await sv.UploadFileAsync(nhatKy.MaNhatKy, "minh-chung.pdf", "application/pdf", pdf);
        Assert.True(kq.CoFileDinhKem);
        Assert.Equal("minh-chung.pdf", kq.TenFileDinhKem);

        // Mentor của phiên xem được file; SV khác bị 404
        var file = await TaoNhatKyService(c, NguoiDungMentor(c)).LayFileAsync(nhatKy.MaNhatKy);
        Assert.Equal(pdf, file.DuLieu);
        var loi404 = await Assert.ThrowsAsync<AppException>(() => TaoNhatKyService(c, NguoiDungSinhVienKhac(c)).LayFileAsync(nhatKy.MaNhatKy));
        Assert.Equal(404, loi404.StatusCode);

        // Sai magic bytes -> 422
        var loi = await Assert.ThrowsAsync<AppException>(() => sv.UploadFileAsync(
            nhatKy.MaNhatKy, "minh-chung.pdf", "application/pdf", System.Text.Encoding.ASCII.GetBytes("khong phai pdf")));
        Assert.Equal(422, loi.StatusCode);

        // Đã duyệt -> không sửa được file đính kèm (409)
        await TaoNhatKyService(c, NguoiDungMentor(c)).DuyetAsync(nhatKy.MaNhatKy, new DuyetNhatKyRequest
        {
            Duyet = true,
            DanhGia = 9,
            NhanXet = "Tốt"
        });
        var loi409 = await Assert.ThrowsAsync<AppException>(() => sv.UploadFileAsync(nhatKy.MaNhatKy, "minh-chung.pdf", "application/pdf", pdf));
        Assert.Equal(409, loi409.StatusCode);
    }

    [Fact]
    public async Task P33_MentorDuyet_CanDiem_GiangVienDanhGiaSauKhiDuyet()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var nhatKy = await TaoNhatKyService(c, NguoiDungSinhVien(c)).TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 1,
            NoiDungCongViec = "Viết API"
        });

        var giangVien = TaoNhatKyService(c, NguoiDungGiangVien(c));

        var loi = await Assert.ThrowsAsync<AppException>(() => giangVien.DanhGiaAsync(
            nhatKy.MaNhatKy,
            new DanhGiaGiangVienRequest { DanhGia = 8 }));

        Assert.Equal(409, loi.StatusCode);

        var daDuyet = await TaoNhatKyService(c, NguoiDungMentor(c)).DuyetAsync(nhatKy.MaNhatKy, new DuyetNhatKyRequest
        {
            Duyet = true,
            DanhGia = 9,
            NhanXet = "Tốt"
        });

        Assert.Equal(TrangThaiDuyetNhatKy.DaDuyet, daDuyet.TrangThaiDuyet);
        Assert.Equal(9, (int)daDuyet.DanhGiaMentor!.Value);

        var danhGia = await giangVien.DanhGiaAsync(nhatKy.MaNhatKy, new DanhGiaGiangVienRequest
        {
            DanhGia = 8,
            NhanXet = "Đạt yêu cầu"
        });

        Assert.Equal(8, (int)danhGia.DanhGiaGiangVien!.Value);
    }

    [Fact]
    public async Task P33_DuyetThay_Trong7Ngay_Tra409()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var nhatKy = await TaoNhatKyService(c, NguoiDungSinhVien(c)).TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 2,
            NoiDungCongViec = "Kiểm thử"
        });

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoNhatKyService(c, NguoiDungGiangVien(c))
            .DuyetThayAsync(nhatKy.MaNhatKy, new DuyetThayNhatKyRequest
            {
                DanhGia = 7,
                LyDo = "Mentor bận"
            }));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P33_DuyetThay_Sau7Ngay_ThanhCong()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var nhatKy = await TaoNhatKyService(c, NguoiDungSinhVien(c)).TaoAsync(new TaoNhatKyTuanRequest
        {
            MaPhien = phien.MaPhien,
            Tuan = 3,
            NoiDungCongViec = "Kiểm thử"
        });

        // Đẩy ngày nộp về 8 ngày trước để đủ điều kiện duyệt thay
        var banGhi = await c.Db.NhatKyTuans.FirstAsync(n => n.Id == nhatKy.MaNhatKy);
        banGhi.NgayNop = DateTime.UtcNow.AddDays(-(GioiHanP3.SoNgayChoMentorDuyet + 1));
        await c.Db.SaveChangesAsync();

        var kq = await TaoNhatKyService(c, NguoiDungGiangVien(c)).DuyetThayAsync(nhatKy.MaNhatKy, new DuyetThayNhatKyRequest
        {
            DanhGia = 7,
            LyDo = "Mentor không phản hồi quá 7 ngày"
        });

        Assert.True(kq.LaDuyetThay);
        Assert.Equal(TrangThaiDuyetNhatKy.DaDuyet, kq.TrangThaiDuyet);
        Assert.Equal(7, (int)kq.DanhGiaGiangVien!.Value);
    }

    // ===================================================================
    // P3.4 — Lịch nộp báo cáo
    // ===================================================================

    [Fact]
    public async Task P34_LichCaNhan_SuaXoaCuaMinh_Ok_QuaHanMocChung_422_LichNguoiKhac_404()
    {
        var c = await ChuanBiAsync();
        var mocChung = await TaoLichAsync(c, new DateTime(2026, 12, 1, 23, 59, 0, DateTimeKind.Utc));
        var gv = TaoLichService(c, NguoiDungGiangVien(c));

        var rieng = await gv.TaoCaNhanAsync(new TaoLichCaNhanRequest
        {
            MaDot = c.MaDot,
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo riêng",
            HanNop = new DateTime(2026, 11, 30, 23, 59, 0, DateTimeKind.Utc)
        });

        // Sửa của chính mình OK (trong hạn mốc chung).
        var daSua = await gv.SuaCaNhanAsync(rieng.MaLich, new SuaLichBaoCaoRequest
        {
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo riêng (sửa)",
            HanNop = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc),
            BatBuoc = true
        });
        Assert.Equal("Báo cáo riêng (sửa)", daSua.TieuDe);

        // Sửa muộn hơn mốc chung → 422.
        var loi422 = await Assert.ThrowsAsync<AppException>(() => gv.SuaCaNhanAsync(rieng.MaLich,
            new SuaLichBaoCaoRequest
            {
                Loai = LoaiLichBaoCao.BaoCao,
                TieuDe = "Muộn",
                HanNop = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc),
                BatBuoc = true
            }));
        Assert.Equal(422, loi422.StatusCode);

        // GV khác (không có hồ sơ GV trùng) sửa lịch này → 404.
        var gvKhac = TaoLichService(c, new FakeCurrentUser
        {
            MaNguoiDung = Guid.NewGuid().ToString(),
            VaiTro = VaiTro.GiangVien
        });
        var loi404 = await Assert.ThrowsAsync<AppException>(() => gvKhac.SuaCaNhanAsync(rieng.MaLich,
            new SuaLichBaoCaoRequest
            {
                Loai = LoaiLichBaoCao.BaoCao,
                TieuDe = "Sửa lén",
                HanNop = new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc),
                BatBuoc = true
            }));
        Assert.Equal(404, loi404.StatusCode);

        // Xoá lịch của mình OK; mốc chung vẫn nguyên.
        await gv.XoaCaNhanAsync(rieng.MaLich);
        Assert.DoesNotContain(await c.Db.LichBaoCaos.AsNoTracking().ToListAsync(), l => l.Id == rieng.MaLich);
        Assert.Contains(await c.Db.LichBaoCaos.AsNoTracking().ToListAsync(), l => l.Id == mocChung.MaLich);
    }

    [Fact]
    public async Task P34_GiaoVuTaoMocChung_Tra403()
    {
        var c = await ChuanBiAsync();

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoLichService(c, GiaoVu()).TaoAsync(
            new TaoLichBaoCaoRequest
            {
                MaDot = c.MaDot,
                Loai = LoaiLichBaoCao.BaoCao,
                TieuDe = "Báo cáo",
                HanNop = DateTime.UtcNow.AddDays(30)
            }));

        Assert.Equal(403, loi.StatusCode);
    }

    [Fact]
    public async Task P34_LichCaNhan_GVHD_MuonHonMocChung_Tra422_DungHan_ThanhCong()
    {
        var c = await ChuanBiAsync();
        var mocChung = await TaoLichAsync(c, new DateTime(2026, 12, 1, 23, 59, 0, DateTimeKind.Utc));
        Assert.Null(mocChung.MaGiangVien);

        var gv = TaoLichService(c, NguoiDungGiangVien(c));

        var loi = await Assert.ThrowsAsync<AppException>(() => gv.TaoCaNhanAsync(new TaoLichCaNhanRequest
        {
            MaDot = c.MaDot,
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo riêng muộn",
            HanNop = new DateTime(2026, 12, 5, 23, 59, 0, DateTimeKind.Utc)
        }));
        Assert.Equal(422, loi.StatusCode);

        var rieng = await gv.TaoCaNhanAsync(new TaoLichCaNhanRequest
        {
            MaDot = c.MaDot,
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo riêng đúng hạn",
            HanNop = new DateTime(2026, 11, 30, 23, 59, 0, DateTimeKind.Utc)
        });

        Assert.Equal(c.MaGiangVien, rieng.MaGiangVien);
    }

    [Fact]
    public async Task BieuMau_CRUD_QuyenGiaoVuAdmin()
    {
        var c = await ChuanBiAsync();
        var service = TaoBieuMauService(c, GiaoVu());

        var daTao = await service.TaoAsync(new TaoBieuMauRequest
        {
            TenBieuMau = "PL.06 — Báo cáo thực tập",
            Loai = LoaiBieuMau.BaoCao,
            FileUrl = "https://example.edu.vn/pl06.docx",
            ThuTu = 3
        });
        Assert.Equal("PL.06 — Báo cáo thực tập", daTao.TenBieuMau);

        var ds = await TaoBieuMauService(c, NguoiDungGiangVien(c)).DanhSachAsync();
        Assert.Contains(ds, b => b.MaBieuMau == daTao.MaBieuMau);

        var loi = await Assert.ThrowsAsync<AppException>(() =>
            TaoBieuMauService(c, NguoiDungGiangVien(c)).TaoAsync(new TaoBieuMauRequest
            {
                TenBieuMau = "X",
                Loai = LoaiBieuMau.NhatKy
            }));
        Assert.Equal(403, loi.StatusCode);

        var daSua = await service.SuaAsync(daTao.MaBieuMau, new SuaBieuMauRequest
        {
            TenBieuMau = "PL.06 — Báo cáo thực tập (mới)",
            Loai = LoaiBieuMau.BaoCao,
            ThuTu = 4
        });
        Assert.Equal(4, daSua.ThuTu);

        await service.XoaAsync(daTao.MaBieuMau);
        Assert.DoesNotContain(await service.DanhSachAsync(), b => b.MaBieuMau == daTao.MaBieuMau);
    }

    private static BieuMauService TaoBieuMauService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    [Fact]
    public async Task P34_TaoLich_TrungLoaiTrongDot_Tra409()
    {
        var c = await ChuanBiAsync();
        await TaoLichAsync(c);

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoLichAsync(c));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P34_KhoaLich_ChuyenBaiMuonThanhKhoa_VaChanNop()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var lich = await TaoLichAsync(c, DateTime.UtcNow.AddMinutes(-5));

        var baiNop = await TaoBaiNopService(c, NguoiDungSinhVien(c)).NopAsync(new TaoBaiNopRequest
        {
            MaPhien = phien.MaPhien,
            MaLich = lich.MaLich,
            TenGocFile = "bao-cao.pdf",
            UrlFile = "/files/bao-cao.pdf"
        });

        Assert.Equal(TrangThaiNopBai.Muon, baiNop.TrangThaiNop);

        var daKhoa = await TaoLichService(c, NguoiDuyetToTrinh()).DoiKhoaAsync(lich.MaLich,
            new DoiKhoaLichBaoCaoRequest { DaKhoa = true, GhiChu = "Hết hạn" });

        Assert.True(daKhoa.DaKhoa);

        var banGhi = await c.Db.BaiNops.FirstAsync(b => b.Id == baiNop.MaBaiNop);
        Assert.Equal(TrangThaiNopBai.Khoa, banGhi.TrangThaiNop);

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoBaiNopService(c, NguoiDungSinhVien(c))
            .NopAsync(new TaoBaiNopRequest
            {
                MaPhien = phien.MaPhien,
                MaLich = lich.MaLich,
                TenGocFile = "lan-2.pdf",
                UrlFile = "/files/lan-2.pdf"
            }));

        Assert.Equal(409, loi.StatusCode);
    }

    // ===================================================================
    // P3.5 — Bài nộp nhiều phiên bản
    // ===================================================================

    [Fact]
    public async Task P35_NopLai_TaoPhienBanMoi_VaBoCoHienTai()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var lich = await TaoLichAsync(c);
        var service = TaoBaiNopService(c, NguoiDungSinhVien(c));

        var lan1 = await service.NopAsync(new TaoBaiNopRequest
        {
            MaPhien = phien.MaPhien,
            MaLich = lich.MaLich,
            TenGocFile = "bao-cao.pdf",
            UrlFile = "/files/bao-cao.pdf"
        });

        var lan2 = await service.NopAsync(new TaoBaiNopRequest
        {
            MaPhien = phien.MaPhien,
            MaLich = lich.MaLich,
            TenGocFile = "bao-cao-v2.pdf",
            UrlFile = "/files/bao-cao-v2.pdf"
        });

        Assert.Equal(1, lan1.PhienBan);
        Assert.Equal(TrangThaiNopBai.DungHan, lan1.TrangThaiNop);
        Assert.Equal(2, lan2.PhienBan);
        Assert.True(lan2.LaPhienBanHienTai);

        var ban1 = await c.Db.BaiNops.AsNoTracking().FirstAsync(b => b.Id == lan1.MaBaiNop);
        Assert.False(ban1.LaPhienBanHienTai);

        // Xoá bản hiện tại → khôi phục bản 1
        await service.XoaAsync(lan2.MaBaiNop);

        var banCu = await c.Db.BaiNops.AsNoTracking().FirstAsync(b => b.Id == lan1.MaBaiNop);
        Assert.True(banCu.LaPhienBanHienTai);
    }

    [Fact]
    public async Task P35_Validator_FileSaiDinhDang_TraLoi()
    {
        var validator = new TaoBaiNopRequestValidator();

        var kq = await validator.ValidateAsync(new TaoBaiNopRequest
        {
            MaPhien = "phien",
            MaLich = "lich",
            TenGocFile = "malware.exe",
            UrlFile = "/files/malware.exe"
        });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "TenGocFile");
    }

    [Fact]
    public async Task P35_BaiNop_KhongCanDuyet_GiangVienChamDiem()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var lich = await TaoLichAsync(c);

        var baiNop = await TaoBaiNopService(c, NguoiDungSinhVien(c)).NopAsync(new TaoBaiNopRequest
        {
            MaPhien = phien.MaPhien,
            MaLich = lich.MaLich,
            TenGocFile = "bao-cao.pdf",
            UrlFile = "/files/bao-cao.pdf"
        });

        // Nộp là có, không chờ duyệt
        Assert.Equal(TrangThaiDuyetBaiNop.DaDuyet, baiNop.TrangThaiDuyet);
        Assert.Null(baiNop.Diem);

        var kq = await TaoBaiNopService(c, NguoiDungGiangVien(c)).ChamAsync(baiNop.MaBaiNop, new ChamBaiNopRequest
        {
            Diem = 8.5m,
            NhanXet = "Đạt yêu cầu"
        });

        Assert.Equal(8.5m, kq.Diem);
        Assert.Equal("Đạt yêu cầu", kq.NhanXet);
        Assert.Equal(NguoiDungGiangVien(c).MaNguoiDung, kq.NguoiCham);
        Assert.NotNull(kq.NgayCham);

        // Đã chấm thì sinh viên không xoá được
        var loi = await Assert.ThrowsAsync<AppException>(() => TaoBaiNopService(c, NguoiDungSinhVien(c))
            .XoaAsync(baiNop.MaBaiNop));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P35_ChamDiemNgoaiKhoang_Tra422()
    {
        var c = await ChuanBiAsync();
        var phien = await TaoPhienAsync(c);
        var lich = await TaoLichAsync(c);

        var baiNop = await TaoBaiNopService(c, NguoiDungSinhVien(c)).NopAsync(new TaoBaiNopRequest
        {
            MaPhien = phien.MaPhien,
            MaLich = lich.MaLich,
            TenGocFile = "bao-cao.pdf",
            UrlFile = "/files/bao-cao.pdf"
        });

        var validator = new ChamBaiNopRequestValidator();

        var kq = await validator.ValidateAsync(new ChamBaiNopRequest { Diem = 11m });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "Diem");

        // Sinh viên không được chấm điểm
        var loi = await Assert.ThrowsAsync<AppException>(() => TaoBaiNopService(c, NguoiDungSinhVien(c))
            .ChamAsync(baiNop.MaBaiNop, new ChamBaiNopRequest { Diem = 9m }));

        Assert.Equal(404, loi.StatusCode);
    }

    // ===================================================================
    // P3.6 — Tờ trình doanh nghiệp ngoài
    // ===================================================================

    private static TaoToTrinhDnNgoaiRequest ToTrinhRequest(BoiCanh c, string? maSoThue = "0399999999") => new()
    {
        MaDot = c.MaDot,
        TenDoanhNghiep = "Công ty Ngoài",
        MaSoThue = maSoThue,
        DiaChi = "123 Nguyễn Văn Linh, Đà Nẵng",
        LinhVuc = "Phần mềm",
        ViTriThucTap = "Backend Intern",
        NguoiHuongDan = "Trần Văn A",
        EmailNguoiHuongDan = "hr@congtyngoai.vn"
    };

    [Fact]
    public async Task P36_SinhVienNopToTrinh_TrungDot_Tra409()
    {
        var c = await ChuanBiAsync();
        var service = TaoToTrinhService(c, NguoiDungSinhVien(c));

        var kq = await service.TaoAsync(ToTrinhRequest(c));

        Assert.Equal(TrangThaiDuyetToTrinh.ChoDuyet, kq.TrangThaiDuyet);

        var loi = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(ToTrinhRequest(c)));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P36_DuyetKhongCoMst_KhongGanDoanhNghiep_Tra422()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c, maSoThue: null));

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoToTrinhService(c, NguoiDuyetToTrinh())
            .DuyetAsync(toTrinh.MaToTrinh, new DuyetToTrinhRequest { Duyet = true }));

        Assert.Equal(422, loi.StatusCode);
    }

    [Fact]
    public async Task P36_DuyetCoMst_TuTaoDoanhNghiepNgoaiLienKet()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c));

        var kq = await TaoToTrinhService(c, NguoiDuyetToTrinh()).DuyetAsync(toTrinh.MaToTrinh, new DuyetToTrinhRequest
        {
            Duyet = true,
            GhiChuKiemTra = "Đã xác minh"
        });

        Assert.Equal(TrangThaiDuyetToTrinh.DaDuyet, kq.TrangThaiDuyet);
        Assert.NotNull(kq.MaDoanhNghiep);

        var doanhNghiep = await c.Db.DoanhNghieps.AsNoTracking()
            .FirstAsync(d => d.Id == kq.MaDoanhNghiep);

        Assert.Equal("0399999999", doanhNghiep.MaSoThue);
        Assert.Equal(LoaiDoanhNghiep.NgoaiLienKet, doanhNghiep.LoaiDoanhNghiep);
    }

    [Fact]
    public async Task P36_DuyetCoMst_TrungDoanhNghiepDaXoaMem_Tra409()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c));

        c.Db.DoanhNghieps.Add(new DoanhNghiep
        {
            TenDoanhNghiep = "Công ty đã xoá",
            MaSoThue = "0399999999",
            DaXoa = true
        });
        await c.Db.SaveChangesAsync();

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoToTrinhService(c, NguoiDuyetToTrinh())
            .DuyetAsync(toTrinh.MaToTrinh, new DuyetToTrinhRequest { Duyet = true }));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P36_GiaoVuDuyetToTrinh_GiuNguyenNhanh404()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c));

        // Service giữ nhánh 404 cũ cho người không có quyền duyệt (HTTP bị 403 ở [Authorize]).
        var loi = await Assert.ThrowsAsync<AppException>(() => TaoToTrinhService(c, GiaoVu())
            .DuyetAsync(toTrinh.MaToTrinh, new DuyetToTrinhRequest { Duyet = true }));

        Assert.Equal(404, loi.StatusCode);
    }

    [Fact]
    public async Task P36_GiaoVuKiemNhiemTrungBoMon_DuyetToTrinhDuoc()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c));

        var kq = await TaoToTrinhService(c, GiaoVuKiemTruongBoMon())
            .DuyetAsync(toTrinh.MaToTrinh, new DuyetToTrinhRequest { Duyet = true });

        Assert.Equal(TrangThaiDuyetToTrinh.DaDuyet, kq.TrangThaiDuyet);
        Assert.NotNull(kq.MaDoanhNghiep);
    }

    [Fact]
    public async Task P36_SinhVienKhacSuaToTrinh_Tra404()
    {
        var c = await ChuanBiAsync();
        var toTrinh = await TaoToTrinhService(c, NguoiDungSinhVien(c)).TaoAsync(ToTrinhRequest(c));

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoToTrinhService(c, NguoiDungSinhVienKhac(c))
            .SuaAsync(toTrinh.MaToTrinh, new SuaToTrinhDnNgoaiRequest
            {
                TenDoanhNghiep = "Sửa lén"
            }));

        Assert.Equal(404, loi.StatusCode);
    }

    // ===================================================================
    // P3.7a — Chứng chỉ ngoại ngữ
    // ===================================================================

    [Fact]
    public async Task P37_ChungChi_TaoXacMinh_SuaSauKhiXacMinh_Tra409()
    {
        var c = await ChuanBiAsync();
        var sv = TaoHoSoService(c, NguoiDungSinhVien(c));

        var chungChi = await sv.TaoChungChiAsync(new TaoChungChiRequest
        {
            TenChungChi = "IELTS",
            NgonNgu = "Tiếng Anh",
            SoDiem = 7.5m,
            CapDo = "B2"
        });

        Assert.Equal(TrangThaiXacMinhChungChi.ChoXacMinh, chungChi.TrangThaiXacMinh);

        var daXacMinh = await TaoHoSoService(c, NguoiDuyetToTrinh()).XacMinhChungChiAsync(
            chungChi.MaChungChi,
            new XacMinhChungChiRequest { Duyet = true, GhiChu = "Đã đối chiếu bản gốc" });

        Assert.Equal(TrangThaiXacMinhChungChi.DaXacMinh, daXacMinh.TrangThaiXacMinh);

        var loi = await Assert.ThrowsAsync<AppException>(() => sv.SuaChungChiAsync(
            chungChi.MaChungChi,
            new SuaChungChiRequest { TenChungChi = "IELTS", SoDiem = 8m }));

        Assert.Equal(409, loi.StatusCode);
    }

    [Fact]
    public async Task P37_ChungChi_SinhVienKhacSua_Tra404()
    {
        var c = await ChuanBiAsync();

        var chungChi = await TaoHoSoService(c, NguoiDungSinhVien(c)).TaoChungChiAsync(new TaoChungChiRequest
        {
            TenChungChi = "TOEIC",
            SoDiem = 800m
        });

        var loi = await Assert.ThrowsAsync<AppException>(() => TaoHoSoService(c, NguoiDungSinhVienKhac(c))
            .SuaChungChiAsync(chungChi.MaChungChi, new SuaChungChiRequest { TenChungChi = "TOEIC", SoDiem = 900m }));

        Assert.Equal(404, loi.StatusCode);
    }

    [Fact]
    public async Task P37_ChungChi_UploadFileScan_HopLeVaSaiMagicVaSinhVienKhac()
    {
        var c = await ChuanBiAsync();
        var sv = TaoHoSoService(c, NguoiDungSinhVien(c));
        var chungChi = await sv.TaoChungChiAsync(new TaoChungChiRequest
        {
            TenChungChi = "IELTS",
            SoDiem = 7m
        });
        var pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 file scan mau");

        var kq = await sv.UploadFileChungChiAsync(chungChi.MaChungChi, "scan.pdf", "application/pdf", pdf);
        Assert.True(kq.CoFileScan);
        Assert.Equal("scan.pdf", kq.TenFileScan);

        var file = await TaoHoSoService(c, NguoiDuyetToTrinh()).LayFileChungChiAsync(chungChi.MaChungChi);
        Assert.Equal(pdf, file.DuLieu);

        var loi = await Assert.ThrowsAsync<AppException>(() => sv.UploadFileChungChiAsync(
            chungChi.MaChungChi, "scan.pdf", "application/pdf", System.Text.Encoding.ASCII.GetBytes("khong phai pdf")));
        Assert.Equal(422, loi.StatusCode);

        var loi404 = await Assert.ThrowsAsync<AppException>(() => TaoHoSoService(c, NguoiDungSinhVienKhac(c))
            .UploadFileChungChiAsync(chungChi.MaChungChi, "scan.pdf", "application/pdf", pdf));
        Assert.Equal(404, loi404.StatusCode);
    }

    [Fact]
    public async Task P37_Validator_ChungChi_DiemVuotNumeric_TraLoi()
    {
        var validator = new TaoChungChiRequestValidator();

        var kq = await validator.ValidateAsync(new TaoChungChiRequest
        {
            TenChungChi = "IELTS",
            SoDiem = 100m
        });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "SoDiem");
    }

    // ===================================================================
    // P3.7b — Kỹ năng
    // ===================================================================

    [Fact]
    public async Task P37_KyNang_TrungDanhMuc_Tra409_VaKhoiPhucSauKhiXoaMem()
    {
        var c = await ChuanBiAsync();
        var sv = TaoHoSoService(c, NguoiDungSinhVien(c));

        var kyNang = await sv.TaoKyNangAsync(new TaoKyNangRequest
        {
            MaDanhMucKyNang = MaDanhMucKyNang,
            MucDo = 7,
            SoNamKinhNghiem = 1.5m
        });

        Assert.Equal("C# / .NET", kyNang.TenKyNang);

        var loi = await Assert.ThrowsAsync<AppException>(() => sv.TaoKyNangAsync(new TaoKyNangRequest
        {
            MaDanhMucKyNang = MaDanhMucKyNang
        }));

        Assert.Equal(409, loi.StatusCode);

        await sv.XoaKyNangAsync(kyNang.MaKyNang);

        var khoiPhuc = await sv.TaoKyNangAsync(new TaoKyNangRequest
        {
            MaDanhMucKyNang = MaDanhMucKyNang,
            MucDo = 9
        });

        Assert.Equal(kyNang.MaKyNang, khoiPhuc.MaKyNang);
        Assert.Equal(9, (int)khoiPhuc.MucDo!.Value);

        var conHieuLuc = await sv.DanhSachKyNangAsync(new KyNangQuery());
        Assert.Single(conHieuLuc);
    }

    [Fact]
    public async Task P37_Validator_KyNang_MucDoNgoaiKhoang_TraLoi()
    {
        var validator = new TaoKyNangRequestValidator();

        var kq = await validator.ValidateAsync(new TaoKyNangRequest
        {
            MaDanhMucKyNang = MaDanhMucKyNang,
            MucDo = 11,
            SoNamKinhNghiem = 100m
        });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "MucDo");
        Assert.Contains(kq.Errors, e => e.PropertyName == "SoNamKinhNghiem");
    }

    // ===================================================================
    // P3.7c — Kinh nghiệm
    // ===================================================================

    [Fact]
    public async Task P37_KinhNghiem_ThemSuaXoa_ThanhCong()
    {
        var c = await ChuanBiAsync();
        var sv = TaoHoSoService(c, NguoiDungSinhVien(c));

        var kq = await sv.TaoKinhNghiemAsync(new TaoKinhNghiemRequest
        {
            TenCongTy = "Công ty ABC",
            ViTriLamViec = "Thực tập sinh",
            TuNgay = new DateOnly(2025, 6, 1),
            DenNgay = new DateOnly(2025, 8, 31)
        });

        Assert.Equal("Công ty ABC", kq.TenCongTy);

        var sua = await sv.SuaKinhNghiemAsync(kq.MaKinhNghiem, new SuaKinhNghiemRequest
        {
            TenCongTy = "Công ty ABC",
            ViTriLamViec = "Junior Developer"
        });

        Assert.Equal("Junior Developer", sua.ViTriLamViec);

        await sv.XoaKinhNghiemAsync(kq.MaKinhNghiem);

        var ds = await sv.DanhSachKinhNghiemAsync(new KinhNghiemQuery());
        Assert.Empty(ds);
    }

    [Fact]
    public async Task P37_Validator_KinhNghiem_NgayKetThucTruocNgayBatDau_TraLoi()
    {
        var validator = new TaoKinhNghiemRequestValidator();

        var kq = await validator.ValidateAsync(new TaoKinhNghiemRequest
        {
            TenCongTy = "ABC",
            TuNgay = new DateOnly(2026, 1, 1),
            DenNgay = new DateOnly(2025, 1, 1)
        });

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "denNgay");
    }

    // ===================================================================
    // Quản lý xem toàn bộ dữ liệu
    // ===================================================================

    [Fact]
    public async Task QuanLy_XemDuocPhienCuaSinhVienKhac()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c);

        var ds = await TaoPhienService(c, GiaoVu()).DanhSachAsync(new PhienOjtQuery());

        Assert.Single(ds.Items);

        var dsSv = await TaoPhienService(c, NguoiDungSinhVienKhac(c)).DanhSachAsync(new PhienOjtQuery());

        Assert.Empty(dsSv.Items);
    }
}
