using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Ojt.Infrastructure.Recruitment;
using Ojt.Infrastructure.Users;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử tách vai trò nội bộ HR / Mentor trong doanh nghiệp:
/// HR đăng bài + lọc hồ sơ + gán mentor, mentor chỉ thấy dữ liệu được gán.
/// </summary>
public class HrMentorTests
{
    private const string MaDoanhNghiep = "eeeeeeee-0000-0000-0000-000000000001";
    private const string MaDoanhNghiepKhac = "eeeeeeee-0000-0000-0000-000000000002";
    private static readonly IConfiguration CauHinh = new ConfigurationBuilder().Build();

    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt Dot { get; init; }
        public required NguoiDung NguoiDungHr { get; init; }
        public required NhanVienDn Hr { get; init; }
        public required NguoiDung NguoiDungMentor { get; init; }
        public required NhanVienDn Mentor { get; init; }
        public required SinhVien SinhVien { get; init; }
    }

    /// <summary>
    /// Dựng doanh nghiệp có 1 HR (chỉ HR) + 1 Mentor (chỉ Mentor) và 1 sinh viên.
    /// </summary>
    private static async Task<BoiCanh> ChuanBiAsync(bool coMentor = true)
    {
        var db = TestSupport.TaoDb();

        var dot = new DotOjt
        {
            TenDot = "Đợt HR/Mentor",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = TrangThaiDotOjt.DangDienRa
        };
        db.DotOjts.Add(dot);

        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDoanhNghiep,
            TenDoanhNghiep = "Công ty Sao Việt",
            MaSoThue = "0401234567",
            TrangThai = "DangHopTac"
        });
        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDoanhNghiepKhac,
            TenDoanhNghiep = "Công ty Khác",
            MaSoThue = "0401234568",
            TrangThai = "DangHopTac"
        });

        var nguoiDungHr = new NguoiDung
        {
            HoTen = "Nguyễn Thu Hồng",
            Email = "hr01@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        var nguoiDungMentor = new NguoiDung
        {
            HoTen = "Phạm Minh Mentor",
            Email = "mentor01@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        var nguoiDungSv = new NguoiDung
        {
            HoTen = "Lê Thị Sinh Viên",
            Email = "sv001@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.AddRange(nguoiDungHr, nguoiDungMentor, nguoiDungSv);

        var hr = new NhanVienDn
        {
            MaDoanhNghiep = MaDoanhNghiep,
            MaNguoiDung = nguoiDungHr.Id,
            ChucDanh = "Chuyên viên tuyển dụng",
            VaiTroNoiBo = VaiTroNoiBo.Hr
        };
        var mentor = new NhanVienDn
        {
            MaDoanhNghiep = MaDoanhNghiep,
            MaNguoiDung = nguoiDungMentor.Id,
            ChucDanh = "Trưởng nhóm phát triển",
            VaiTroNoiBo = coMentor ? VaiTroNoiBo.Mentor : VaiTroNoiBo.Hr
        };
        db.NhanVienDns.AddRange(hr, mentor);

        var sinhVien = new SinhVien
        {
            MaNguoiDung = nguoiDungSv.Id,
            MaSoSinhVien = "2112345",
            Lop = "21CNTT1",
            NganhHoc = "Công nghệ thông tin",
            NguoiDung = nguoiDungSv
        };
        db.SinhViens.Add(sinhVien);

        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            Dot = dot,
            NguoiDungHr = nguoiDungHr,
            Hr = hr,
            NguoiDungMentor = nguoiDungMentor,
            Mentor = mentor,
            SinhVien = sinhVien
        };
    }

    private static FakeCurrentUser Hr(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungHr.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    private static FakeCurrentUser Mentor(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungMentor.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    private static BaiTuyenDungService TaoBaiService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), new FakeThongBaoNotifier());

    private static UngTuyenService TaoUngTuyenService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), new FakeEmailSender(), new FakeThongBaoNotifier());

    private static TaoBaiTuyenDungRequest BaiRequest(BoiCanh c) => new()
    {
        MaDot = c.Dot.Id,
        TenViTri = "Thực tập Backend .NET",
        SoLuong = 2
    };

    private static async Task<BaiTuyenDung> TaoBaiDaDuyetAsync(BoiCanh c, string maHr = "")
    {
        var bai = new BaiTuyenDung
        {
            MaDot = c.Dot.Id,
            MaDoanhNghiep = MaDoanhNghiep,
            MaHrPhuTrach = string.IsNullOrWhiteSpace(maHr) ? c.Hr.Id : maHr,
            TenViTri = "Thực tập Backend .NET",
            SoLuong = 2,
            SoLuongConLai = 2,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        };
        c.Db.BaiTuyenDungs.Add(bai);
        await c.Db.SaveChangesAsync();
        return bai;
    }

    private static async Task<HoSoUngTuyen> TaoHoSoAsync(BoiCanh c, BaiTuyenDung bai, string trangThai, string? maMentor = null)
    {
        var hoSo = new HoSoUngTuyen
        {
            MaSinhVien = c.SinhVien.Id,
            MaBai = bai.Id,
            MaMentor = maMentor,
            NgayGanMentor = maMentor is null ? null : DateTime.UtcNow,
            TrangThai = trangThai,
            NgayNop = DateTime.UtcNow
        };
        c.Db.HoSoUngTuyens.Add(hoSo);
        await c.Db.SaveChangesAsync();
        return hoSo;
    }

    // -------------------------------------------------------------------
    // Bài tuyển dụng: chỉ HR/CaHai được đăng
    // -------------------------------------------------------------------

    [Fact]
    public async Task Mentor_KhongDuocDangBai_403()
    {
        var c = await ChuanBiAsync();
        var service = TaoBaiService(c, Mentor(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(BaiRequest(c)));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Hr_DangBai_LuuMaHrPhuTrach()
    {
        var c = await ChuanBiAsync();
        var service = TaoBaiService(c, Hr(c));

        var kq = await service.TaoAsync(BaiRequest(c));

        Assert.Equal(c.Hr.Id, kq.MaHrPhuTrach);
        Assert.Equal("Nguyễn Thu Hồng", kq.TenHrPhuTrach);
        Assert.Equal(TrangThaiDuyetBaiTuyenDung.ChoDuyet, kq.TrangThaiDuyet);
    }

    [Fact]
    public async Task Mentor_KhongDuocDongBaiCuaDoanhNghiep_403()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);

        var service = TaoBaiService(c, Mentor(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.DongAsync(bai.Id));

        Assert.Equal(403, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // Danh sách hồ sơ: HR thấy cả DN, Mentor chỉ thấy hồ sơ được gán
    // -------------------------------------------------------------------

    [Fact]
    public async Task Hr_ThayToanBoHoSoCuaDoanhNghiep()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);
        await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet, c.Mentor.Id);

        var service = TaoUngTuyenService(c, Hr(c));
        var kq = await service.DanhSachAsync(new HoSoUngTuyenQuery { Page = 1, PageSize = 20 });

        Assert.Equal(2, kq.TotalItems);
    }

    [Fact]
    public async Task DanhSach_TraKemHoSoCaNhanDaNop()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);

        var cv = new HoSoCaNhan
        {
            MaSinhVien = c.SinhVien.Id,
            TieuDe = "CV Backend .NET",
            ViTriMongMuon = "Thực tập sinh Backend",
            UrlFileCv = "https://example.com/cv.pdf"
        };
        c.Db.HoSoCaNhans.Add(cv);
        await c.Db.SaveChangesAsync();

        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);
        hoSo.MaHoSoCaNhan = cv.Id;
        await c.Db.SaveChangesAsync();

        var service = TaoUngTuyenService(c, Hr(c));
        var kq = await service.DanhSachAsync(new HoSoUngTuyenQuery { Page = 1, PageSize = 20 });

        var item = Assert.Single(kq.Items);
        Assert.Equal(cv.Id, item.MaHoSoCaNhan);
        Assert.Equal("CV Backend .NET", item.TieuDeHoSo);
        Assert.Equal("Thực tập sinh Backend", item.ViTriMongMuon);
        Assert.Equal("https://example.com/cv.pdf", item.UrlFileCv);
    }

    [Fact]
    public async Task Mentor_ChiThayHoSoDuocGan()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);
        await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet, c.Mentor.Id);

        var service = TaoUngTuyenService(c, Mentor(c));
        var kq = await service.DanhSachAsync(new HoSoUngTuyenQuery { Page = 1, PageSize = 20 });

        Assert.Equal(1, kq.TotalItems);
        Assert.Equal(c.Mentor.Id, kq.Items[0].MaMentor);
    }

    [Fact]
    public async Task Mentor_KhongXemDuocHoSoChuaGan_404()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var service = TaoUngTuyenService(c, Mentor(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.ChiTietAsync(hoSo.Id));

        Assert.Equal(404, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // Gán mentor
    // -------------------------------------------------------------------

    [Fact]
    public async Task GanMentor_ThanhCong_LuuNgayGan()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var service = TaoUngTuyenService(c, Hr(c));
        var kq = await service.GanMentorAsync(hoSo.Id, new GanMentorRequest { MaMentor = c.Mentor.Id });

        Assert.Equal(c.Mentor.Id, kq.MaMentor);
        Assert.Equal("Phạm Minh Mentor", kq.TenMentor);
        Assert.NotNull(kq.NgayGanMentor);
    }

    [Fact]
    public async Task GanMentor_NhanVienChiLaHr_BiChan422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var service = TaoUngTuyenService(c, Hr(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.GanMentorAsync(hoSo.Id, new GanMentorRequest { MaMentor = c.Hr.Id }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task GanMentor_KhacDoanhNghiep_BiChan422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var nguoiDungKhac = new NguoiDung
        {
            HoTen = "Mentor công ty khác",
            Email = "mentor.khac@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.Add(nguoiDungKhac);
        var mentorKhac = new NhanVienDn
        {
            MaDoanhNghiep = MaDoanhNghiepKhac,
            MaNguoiDung = nguoiDungKhac.Id,
            VaiTroNoiBo = VaiTroNoiBo.Mentor
        };
        c.Db.NhanVienDns.Add(mentorKhac);
        await c.Db.SaveChangesAsync();

        var service = TaoUngTuyenService(c, Hr(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.GanMentorAsync(hoSo.Id, new GanMentorRequest { MaMentor = mentorKhac.Id }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Mentor_KhongDuocGanMentor_403()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet, c.Mentor.Id);

        var service = TaoUngTuyenService(c, Mentor(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.GanMentorAsync(hoSo.Id, new GanMentorRequest { MaMentor = c.Mentor.Id }));

        Assert.Equal(403, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // Tiếp nhận: bắt buộc gán mentor khi doanh nghiệp đã có mentor
    // -------------------------------------------------------------------

    [Fact]
    public async Task TiepNhan_CoMentor_MaNhungKhongChon_BiChan422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, Hr(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task TiepNhan_ChonMentor_GanVaTruSlot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, Hr(c));
        var kq = await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest
        {
            TiepNhan = true,
            MaMentor = c.Mentor.Id
        });

        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, kq.TrangThai);
        Assert.Equal(1, kq.SoLuongConLai);

        var hoSoSau = await c.Db.HoSoUngTuyens.AsNoTracking().FirstAsync(h => h.Id == hoSo.Id);
        Assert.Equal(c.Mentor.Id, hoSoSau.MaMentor);
        Assert.NotNull(hoSoSau.NgayGanMentor);
    }

    [Fact]
    public async Task TiepNhan_HrKiemMentor_TuGanChinhMinh()
    {
        var c = await ChuanBiAsync();
        // Biến HR thành CaHai (HR + Mentor) để mô phỏng doanh nghiệp nhỏ kiêm nhiệm.
        c.Hr.VaiTroNoiBo = VaiTroNoiBo.CaHai;
        await c.Db.SaveChangesAsync();

        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, Hr(c));
        await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true });

        var hoSoSau = await c.Db.HoSoUngTuyens.AsNoTracking().FirstAsync(h => h.Id == hoSo.Id);
        Assert.Equal(c.Hr.Id, hoSoSau.MaMentor);
    }

    [Fact]
    public async Task TiepNhan_DoanhNghiepChuaCoMentor_ChoPhepDeTrong()
    {
        var c = await ChuanBiAsync(coMentor: false);
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, Hr(c));
        var kq = await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true });

        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, kq.TrangThai);

        var hoSoSau = await c.Db.HoSoUngTuyens.AsNoTracking().FirstAsync(h => h.Id == hoSo.Id);
        Assert.Null(hoSoSau.MaMentor);
    }

    // -------------------------------------------------------------------
    // Danh sách mentor
    // -------------------------------------------------------------------

    [Fact]
    public async Task DanhSachMentor_ChiTraVeMentorVaCaHaiCuaDoanhNghiep()
    {
        var c = await ChuanBiAsync();
        var service = TaoUngTuyenService(c, Hr(c));

        var ds = await service.DanhSachMentorAsync(null);

        Assert.Single(ds);
        Assert.Equal(c.Mentor.Id, ds[0].MaNhanVien);
        Assert.Equal(VaiTroNoiBo.Mentor, ds[0].VaiTroNoiBo);
    }

    [Fact]
    public async Task DanhSachMentor_KhongGomHrThuan()
    {
        var c = await ChuanBiAsync();
        c.Mentor.VaiTroNoiBo = VaiTroNoiBo.Hr;
        await c.Db.SaveChangesAsync();

        var service = TaoUngTuyenService(c, Hr(c));
        var ds = await service.DanhSachMentorAsync(null);

        Assert.Empty(ds);
    }

    // -------------------------------------------------------------------
    // Phiên thực tập / bài nộp: mentor chỉ thấy dữ liệu mình phụ trách
    // -------------------------------------------------------------------

    private static async Task<PhienOjt> TaoPhienAsync(BoiCanh c, string? maNhanVien)
    {
        var phien = new PhienOjt
        {
            MaDot = c.Dot.Id,
            MaSinhVien = c.SinhVien.Id,
            MaDoanhNghiep = MaDoanhNghiep,
            MaNhanVien = maNhanVien,
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = TrangThaiPhienOjt.DangThucTap,
            SinhVien = c.SinhVien
        };
        c.Db.PhienOjts.Add(phien);
        await c.Db.SaveChangesAsync();
        return phien;
    }

    [Fact]
    public async Task Mentor_ChiThayPhienDuocPhanCong()
    {
        var c = await ChuanBiAsync();
        var phienCuaMentor = await TaoPhienAsync(c, c.Mentor.Id);
        await TaoPhienAsync(c, c.Hr.Id);

        var service = new PhienOjtService(c.Db, Mentor(c), new FakeAuditLogger(), CauHinh);
        var kq = await service.DanhSachAsync(new PhienOjtQuery { Page = 1, PageSize = 20 });

        Assert.Equal(1, kq.TotalItems);
        Assert.Equal(phienCuaMentor.Id, kq.Items[0].MaPhien);
    }

    [Fact]
    public async Task Mentor_KhongXemPhienNguoiKhac_404()
    {
        var c = await ChuanBiAsync();
        var phienKhac = await TaoPhienAsync(c, c.Hr.Id);

        var service = new PhienOjtService(c.Db, Mentor(c), new FakeAuditLogger(), CauHinh);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.ChiTietAsync(phienKhac.Id));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task Hr_ThayToanBoPhienCuaDoanhNghiep()
    {
        var c = await ChuanBiAsync();
        await TaoPhienAsync(c, c.Mentor.Id);

        var service = new PhienOjtService(c.Db, Hr(c), new FakeAuditLogger(), CauHinh);
        var kq = await service.DanhSachAsync(new PhienOjtQuery { Page = 1, PageSize = 20 });

        Assert.Equal(1, kq.TotalItems);
    }

    [Fact]
    public async Task Mentor_ChiThayBaiNopCuaPhienMinh()
    {
        var c = await ChuanBiAsync();
        var phienMentor = await TaoPhienAsync(c, c.Mentor.Id);
        var phienKhac = await TaoPhienAsync(c, c.Hr.Id);

        // bai_nop.ma_lich là FK bắt buộc → phải có lịch báo cáo thật.
        var lich1 = new LichBaoCao
        {
            MaDot = c.Dot.Id,
            Loai = LoaiLichBaoCao.NhatKy,
            TieuDe = "Nhật ký tuần 1",
            HanNop = DateTime.UtcNow.AddDays(7)
        };
        var lich2 = new LichBaoCao
        {
            MaDot = c.Dot.Id,
            Loai = LoaiLichBaoCao.BaoCao,
            TieuDe = "Báo cáo cuối kỳ",
            HanNop = DateTime.UtcNow.AddDays(30)
        };
        c.Db.LichBaoCaos.AddRange(lich1, lich2);

        c.Db.BaiNops.AddRange(
            new BaiNop { MaPhien = phienMentor.Id, MaLich = lich1.Id, UrlFile = "/f/1.pdf" },
            new BaiNop { MaPhien = phienKhac.Id, MaLich = lich2.Id, UrlFile = "/f/2.pdf" });
        await c.Db.SaveChangesAsync();

        var service = new BaiNopService(c.Db, Mentor(c), new FakeAuditLogger());
        var kq = await service.DanhSachAsync(new BaiNopQuery { Page = 1, PageSize = 20 });

        Assert.Equal(1, kq.TotalItems);
        Assert.Equal(phienMentor.Id, kq.Items[0].MaPhien);
    }

    // -------------------------------------------------------------------
    // Tài khoản nhân viên DN: lưu/kiểm tra loại nhân viên
    // -------------------------------------------------------------------

    private static UserService TaoUserService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), TestSupport.TaoConfig());

    private static TaoNguoiDungRequest TaoNhanVienRequest(BoiCanh c, string? vaiTroNoiBo) => new()
    {
        HoTen = "Nhân viên mới",
        Email = "nhanvien.moi@gmail.com",
        VaiTro = VaiTro.NhanVienDN,
        HoSo = new HoSoRequest
        {
            MaDoanhNghiep = MaDoanhNghiep,
            ChucDanh = "Chuyên viên",
            VaiTroNoiBo = vaiTroNoiBo
        }
    };

    [Fact]
    public async Task TaoNhanVien_LuuVaiTroNoiBo()
    {
        var c = await ChuanBiAsync();
        var service = TaoUserService(c, new FakeCurrentUser { VaiTro = VaiTro.Admin });

        await service.TaoAsync(TaoNhanVienRequest(c, VaiTroNoiBo.Mentor));

        var nhanVien = await c.Db.NhanVienDns.AsNoTracking()
            .FirstAsync(n => n.MaDoanhNghiep == MaDoanhNghiep && n.ChucDanh == "Chuyên viên");
        Assert.Equal(VaiTroNoiBo.Mentor, nhanVien.VaiTroNoiBo);
    }

    [Fact]
    public async Task TaoNhanVien_BoTrongVaiTroNoiBo_MacDinhCaHai()
    {
        var c = await ChuanBiAsync();
        var service = TaoUserService(c, new FakeCurrentUser { VaiTro = VaiTro.Admin });

        await service.TaoAsync(TaoNhanVienRequest(c, null));

        var nhanVien = await c.Db.NhanVienDns.AsNoTracking()
            .FirstAsync(n => n.MaDoanhNghiep == MaDoanhNghiep && n.ChucDanh == "Chuyên viên");
        Assert.Equal(VaiTroNoiBo.CaHai, nhanVien.VaiTroNoiBo);
    }

    [Fact]
    public async Task TaoNhanVien_VaiTroNoiBoKhongHopLe_422()
    {
        var c = await ChuanBiAsync();
        var service = TaoUserService(c, new FakeCurrentUser { VaiTro = VaiTro.Admin });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.TaoAsync(TaoNhanVienRequest(c, "KeToan")));

        Assert.Equal(422, ex.StatusCode);
    }
}
