using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Application.Scoring.Validators;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Companies;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Internship;
using Ojt.Infrastructure.Scoring;
using System.IO.Compression;
using System.Text;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>
/// Kiểm thử nghiệp vụ P4: tính điểm rubric, xếp loại, quản lý rubric, chấm điểm của
/// doanh nghiệp/giảng viên, chốt – ghi đè – khóa điểm, DataScope, dashboard và xuất CSV.
/// </summary>
public class ScoringServiceTests
{
    // -------------------------------------------------------------------
    // Hàm thuần: tính điểm & xếp loại
    // -------------------------------------------------------------------
    [Fact]
    public void TinhDiemTong_TheoTrongSo_QuyDoi0Den100()
    {
        var ds = new List<DiemTieuChiRubric>
        {
            new("tc1", "Thái độ", 20, 8m),
            new("tc2", "Kỹ năng", 40, 7m),
            new("tc3", "Kết quả", 30, 9m),
            new("tc4", "Kỹ năng mềm", 10, 10m)
        };

        // (8*20 + 7*40 + 9*30 + 10*10) * 10 / 100 = 81.00
        Assert.Equal(81.00m, ChamDiemRubric.TinhDiemTong(ds));
    }

    [Fact]
    public void TinhDiemTong_KhongCoTieuChi_TraVe0()
        => Assert.Equal(0m, ChamDiemRubric.TinhDiemTong(new List<DiemTieuChiRubric>()));

    [Theory]
    [InlineData(85, "A")]
    [InlineData(100, "A")]
    [InlineData(84.99, "B")]
    [InlineData(70, "B")]
    [InlineData(69.99, "C")]
    [InlineData(55, "C")]
    [InlineData(54.99, "D")]
    [InlineData(40, "D")]
    [InlineData(39.99, "F")]
    [InlineData(0, "F")]
    public void XepLoai_TheoNguong(double diem, string mongDoi)
        => Assert.Equal(mongDoi, XepLoaiDiem.Tinh((decimal)diem, rutHoacNgung: false));

    [Fact]
    public void XepLoai_UuTienW_KhiRutNgung()
        => Assert.Equal(XepLoai.W, XepLoaiDiem.Tinh(95m, rutHoacNgung: true));

    [Fact]
    public void XepLoai_TraVeI_KhiChuaDuDiem()
        => Assert.Equal(XepLoai.I, XepLoaiDiem.Tinh(null, rutHoacNgung: false));

    [Fact]
    public void DiemCuoiCung_UuTienDiemDieuChinh()
    {
        Assert.Equal(95m, XepLoaiDiem.TinhDiemCuoiCung(80m, 95m));
        Assert.Equal(80m, XepLoaiDiem.TinhDiemCuoiCung(80m, null));
    }

    [Fact]
    public void DiemTuDong_TrongSo30_70()
    {
        // 80 * 30% + 90 * 70% = 87
        Assert.Equal(87m, XepLoaiDiem.TinhDiemTuDong(80m, 90m, 30, 70));
        Assert.Null(XepLoaiDiem.TinhDiemTuDong(null, 90m, 30, 70));
    }

    // -------------------------------------------------------------------
    // Validator
    // -------------------------------------------------------------------
    [Fact]
    public void Validator_TaoRubric_TongTrongSoKhac100_KhongHopLe()
    {
        var request = new TaoBoRubricRequest
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric sai",
            TieuChis = new List<TieuChiRubricRequest>
            {
                new() { TenTieuChi = "A", TrongSo = 50 },
                new() { TenTieuChi = "B", TrongSo = 40 }
            }
        };

        var kq = new TaoBoRubricRequestValidator().Validate(request);

        Assert.False(kq.IsValid);
        Assert.Contains(kq.Errors, e => e.PropertyName == "tieuChis");
    }

    [Fact]
    public void Validator_TaoRubric_TenTieuChiTrung_KhongHopLe()
    {
        var request = new TaoBoRubricRequest
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric trùng",
            TieuChis = new List<TieuChiRubricRequest>
            {
                new() { TenTieuChi = "Thái độ", TrongSo = 50 },
                new() { TenTieuChi = " thái độ ", TrongSo = 50 }
            }
        };

        Assert.False(new TaoBoRubricRequestValidator().Validate(request).IsValid);
    }

    [Fact]
    public void Validator_DieuChinhDiem_ThieuLyDo_KhongHopLe()
    {
        var kq = new DieuChinhDiemRequestValidator()
            .Validate(new DieuChinhDiemRequest { DiemTongDieuChinh = 90m, LyDoSuaDiem = " " });

        Assert.False(kq.IsValid);
    }

    // -------------------------------------------------------------------
    // RubricService
    // -------------------------------------------------------------------
    [Fact]
    public async Task Rubric_TaoThanhCong_TongTrongSo100()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, QuanLy());

        var kq = await service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric mới",
            TieuChis = new List<TieuChiRubricRequest>
            {
                new() { TenTieuChi = "Chuyên cần", TrongSo = 30 },
                new() { TenTieuChi = "Chuyên môn", TrongSo = 70 }
            }
        });

        Assert.Equal(100, kq.TongTrongSo);
        Assert.Equal(2, kq.SoTieuChi);
        Assert.False(kq.DaSuDung);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.Them && x.TenBang == TenBang.BoRubric);
    }

    [Fact]
    public async Task Rubric_KhongPhaiQuanLyDaoTao_Tra403()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric",
            TieuChis = new List<TieuChiRubricRequest> { new() { TenTieuChi = "A", TrongSo = 100 } }
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task Rubric_TrungBoMonKiemNhiem_TaoDuoc()
    {
        await using var c = await BoiCanh.TaoAsync();
        // GV chính + Trưởng bộ môn kiêm nhiệm: được tạo bộ rubric (gắn mẫu chấm điểm lúc tạo đợt).
        var service = TaoRubricService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien, VaiTroPhu = VaiTro.TrungBoMon });

        var kq = await service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric của TBM",
            TieuChis = new List<TieuChiRubricRequest> { new() { TenTieuChi = "A", TrongSo = 100 } }
        });

        Assert.Equal(100, kq.TongTrongSo);
    }

    [Fact]
    public async Task Rubric_TaoMauChuan_KhongGanDot_LocDanhSachDung()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, QuanLy());

        var mau = await service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = null,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Mẫu HKDN DN",
            TieuChis = new List<TieuChiRubricRequest> { new() { TenTieuChi = "A", TrongSo = 100 } }
        });

        Assert.Null(mau.MaDot);
        Assert.Equal(TrangThaiBoRubric.DangHoatDong, mau.TrangThai);

        var dsMau = await service.DanhSachAsync(new RubricQuery { MauChuan = true, PageSize = 100 });
        Assert.Contains(dsMau.Items, x => x.MaBoRubric == mau.MaBoRubric);

        var dsDot = await service.DanhSachAsync(new RubricQuery { MaDot = BoiCanh.MaDot, PageSize = 100 });
        Assert.DoesNotContain(dsDot.Items, x => x.MaBoRubric == mau.MaBoRubric);
    }

    [Fact]
    public async Task Rubric_NhanBanTuMauChuan_SangDot_GiuTenVaDangHoatDong()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, QuanLy());

        var mau = await service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = null,
            Loai = LoaiRubric.GiangVien,
            TenBo = "Mẫu HKDN GV",
            TieuChis = new List<TieuChiRubricRequest> { new() { TenTieuChi = "A", TrongSo = 100 } }
        });

        var banSao = await service.NhanBanAsync(new NhanBanBoRubricRequest
        {
            MaBoRubricNguon = mau.MaBoRubric,
            MaDotDich = BoiCanh.MaDot
        });

        Assert.Equal(BoiCanh.MaDot, banSao.MaDot);
        Assert.Equal("Mẫu HKDN GV", banSao.TenBo);
        Assert.Equal(TrangThaiBoRubric.DangHoatDong, banSao.TrangThai);
        Assert.Equal(100, banSao.TongTrongSo);
    }

    [Fact]
    public async Task Rubric_NhanBanTuMauChuan_KhongChonDotDich_Tra422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, QuanLy());

        var mau = await service.TaoAsync(new TaoBoRubricRequest
        {
            MaDot = null,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Mẫu chưa gắn đợt",
            TieuChis = new List<TieuChiRubricRequest> { new() { TenTieuChi = "A", TrongSo = 100 } }
        });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NhanBanAsync(new NhanBanBoRubricRequest
        {
            MaBoRubricNguon = mau.MaBoRubric
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task Rubric_DaCoPhieuCham_KhongChoSua_Xoa()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoRubricService(c, QuanLy());

        c.Db.DanhGiaThucTaps.Add(new DanhGiaThucTap
        {
            MaPhien = c.Phien1.Id,
            MaBoRubric = c.RubricDn.Id,
            MaNhanVienCham = c.NhanVien1.Id,
            DiemTong = 80m,
            TrangThai = TrangThaiDanhGia.DaCham
        });
        await c.Db.SaveChangesAsync();

        var sua = await Assert.ThrowsAsync<AppException>(() => service.SuaAsync(c.RubricDn.Id,
            new SuaBoRubricRequest { TenBo = "Đổi tên" }));

        var xoa = await Assert.ThrowsAsync<AppException>(() => service.XoaAsync(c.RubricDn.Id));

        Assert.Equal(409, sua.StatusCode);
        Assert.Equal(409, xoa.StatusCode);
    }

    [Fact]
    public async Task Rubric_KichHoatKhiTongTrongSoSai_Tra409()
    {
        await using var c = await BoiCanh.TaoAsync();

        var bo = new BoRubric
        {
            MaDot = BoiCanh.MaDot,
            Loai = LoaiRubric.DoanhNghiep,
            TenBo = "Rubric lỗi",
            TrangThai = TrangThaiBoRubric.NgungHoatDong
        };
        bo.TieuChis.Add(new TieuChiRubric { TenTieuChi = "A", TrongSo = 60, ThuTu = 1 });
        bo.TieuChis.Add(new TieuChiRubric { TenTieuChi = "B", TrongSo = 30, ThuTu = 2 });
        c.Db.BoRubrics.Add(bo);
        await c.Db.SaveChangesAsync();

        var service = TaoRubricService(c, QuanLy());
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.DoiTrangThaiAsync(bo.Id, new DoiTrangThaiBoRubricRequest { TrangThai = TrangThaiBoRubric.DangHoatDong }));

        Assert.Equal(409, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // DanhGiaThucTapService
    // -------------------------------------------------------------------
    [Fact]
    public async Task DanhGiaThucTap_ChamThanhCong_TinhDiemVaGhiAudit()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, Mentor1(c));

        var kq = await service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m));

        Assert.Equal(81.00m, kq.DiemTong);
        Assert.Equal(TrangThaiDanhGia.DaCham, kq.TrangThai);
        Assert.Equal(4, kq.DiemChiTiet.Count);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.Them && x.TenBang == TenBang.DanhGiaThucTap);
    }

    [Fact]
    public async Task DanhGiaThucTap_ChamLanHai_Tra409()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, Mentor1(c));

        await service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 9m, 9m, 9m, 9m)));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_SaiLoaiRubric_Tra422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, Mentor1(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricGv, 8m, 7m)));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_ThieuTieuChi_Tra422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, Mentor1(c));

        var request = ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m);
        request.DiemChiTiet.RemoveAt(0);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.ChamAsync(request));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_GiangVienCham_Tra403()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, new FakeCurrentUser
        {
            MaNguoiDung = c.NguoiDungGv1.Id,
            VaiTro = VaiTro.GiangVien
        });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m)));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_MentorDoanhNghiepKhac_Tra404()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaThucTapService(c, Mentor2(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m)));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_DaXacNhan_KhongChoSua()
    {
        await using var c = await BoiCanh.TaoAsync();

        var cham = await TaoDanhGiaThucTapService(c, Mentor1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m));

        var xacNhan = await TaoDanhGiaThucTapService(c, VanHanh())
            .XacNhanAsync(cham.MaDanhGia, new XacNhanDanhGiaRequest { XacNhan = true });

        Assert.Equal(TrangThaiDanhGia.DaXacNhan, xacNhan.TrangThai);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDanhGiaThucTapService(c, Mentor1(c)).SuaAsync(cham.MaDanhGia,
                new SuaDiemRequest
                {
                    MaBoRubric = c.RubricDn.Id,
                    DiemChiTiet = DiemTheoRubric(c.RubricDn, 9m, 9m, 9m, 9m)
                }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_DiemDaKhoa_KhongChoCham()
    {
        await using var c = await BoiCanh.TaoAsync();

        c.Db.DiemTongKets.Add(new DiemTongKet
        {
            MaDot = BoiCanh.MaDot,
            MaSinhVien = c.SinhVien1.Id,
            TrangThaiKhoa = TrangThaiKhoaDiem.DaKhoa,
            XepLoai = XepLoai.A
        });
        await c.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDanhGiaThucTapService(c, Mentor1(c))
                .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m)));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaThucTap_XoaMemRoiChamLai_ThanhCong()
    {
        await using var c = await BoiCanh.TaoAsync();

        var cham = await TaoDanhGiaThucTapService(c, Mentor1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m));

        await TaoDanhGiaThucTapService(c, VanHanh()).XoaAsync(cham.MaDanhGia);

        var lai = await TaoDanhGiaThucTapService(c, Mentor1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 9m, 9m, 9m, 9m));

        Assert.Equal(90.00m, lai.DiemTong);
        Assert.Equal(TrangThaiDanhGia.DaCham, lai.TrangThai);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.Xoa);
    }

    // -------------------------------------------------------------------
    // DanhGiaSanPhamService
    // -------------------------------------------------------------------
    [Fact]
    public async Task DanhGiaSanPham_ChamThanhCong()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaSanPhamService(c, GiangVien1(c));

        var kq = await service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricGv, 9m, 8m));

        Assert.Equal(85.00m, kq.DiemTong);
        Assert.Equal(2, kq.DiemChiTiet.Count);
        Assert.Equal(TrangThaiDanhGia.DaCham, kq.TrangThai);
    }

    [Fact]
    public async Task DanhGiaSanPham_GiangVienKhacPhuTrach_Tra404()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaSanPhamService(c, GiangVien2(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricGv, 9m, 8m)));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task DanhGiaSanPham_SaiLoaiRubric_Tra422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDanhGiaSanPhamService(c, GiangVien1(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 7m, 9m, 10m)));

        Assert.Equal(422, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // DiemTongKetService
    // -------------------------------------------------------------------
    [Fact]
    public async Task DiemTongKet_ThieuPhieuCham_KhongChotDuoc()
    {
        await using var c = await BoiCanh.TaoAsync();
        var service = TaoDiemTongKetService(c, GiangVien1(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_ChotThanhCong_TinhDiemVaXepLoai()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var kq = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        Assert.Equal(87.00m, kq.DiemTongTuDong);
        Assert.Equal(87.00m, kq.DiemCuoiCung);
        Assert.Equal(XepLoai.A, kq.XepLoai);
        Assert.Equal(TrangThaiKhoaDiem.ChuaKhoa, kq.TrangThaiKhoa);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.Them && x.TenBang == TenBang.DiemTongKet);
    }

    [Fact]
    public async Task DiemTongKet_DanhSach_TraMaGiangVienPhuTrach()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var ds = await TaoDiemTongKetService(c, GiangVien1(c))
            .DanhSachAsync(new DiemTongKetQuery());

        var ban = Assert.Single(ds.Items);
        Assert.Equal(c.Phien1.Id, ban.MaPhien);
        Assert.Equal(c.GiangVien1.Id, ban.MaGiangVien);
        Assert.Equal("Giảng viên 1", ban.TenGiangVien);
    }

    [Fact]
    public async Task DiemTongKet_GiangVienKhongPhuTrach_Tra404()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien2(c))
                .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id }));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_NhanVienDoanhNghiepChot_Tra403()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, Mentor1(c))
                .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_GhiDe_BatBuocLyDo_VaTinhLaiXepLoai()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, GiangVien1(c));
        var ban = await service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var thieuLyDo = await Assert.ThrowsAsync<AppException>(() =>
            service.DieuChinhAsync(ban.MaDiem, new DieuChinhDiemRequest { DiemTongDieuChinh = 60m }));

        Assert.Equal(422, thieuLyDo.StatusCode);

        var kq = await service.DieuChinhAsync(ban.MaDiem, new DieuChinhDiemRequest
        {
            DiemTongDieuChinh = 60m,
            LyDoSuaDiem = "Sinh viên vi phạm nội quy doanh nghiệp"
        });

        Assert.Equal(60m, kq.DiemTongDieuChinh);
        Assert.Equal(60m, kq.DiemCuoiCung);
        Assert.Equal(XepLoai.C, kq.XepLoai);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.GhiDe);
    }

    [Fact]
    public async Task DiemTongKet_KhoaVaCongBo_ChiSauKhiKhoaSinhVienMoiThay()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var truocKhoa = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, SinhVien1(c)).CuaToiAsync(BoiCanh.MaDot));
        Assert.Equal(404, truocKhoa.StatusCode);

        var khoa = await TaoDiemTongKetService(c, TruongKhoa())
            .KhoaAsync(ban.MaDiem, new KhoaDiemRequest { GhiChu = "Công bố đợt 1" });

        Assert.Equal(TrangThaiKhoaDiem.DaKhoa, khoa.TrangThaiKhoa);
        Assert.NotNull(khoa.NgayKhoa);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.KhoaDiem);

        var cuaToi = await TaoDiemTongKetService(c, SinhVien1(c)).CuaToiAsync(BoiCanh.MaDot);
        Assert.Equal(ban.MaDiem, cuaToi.MaDiem);
        Assert.Equal(87.00m, cuaToi.DiemCuoiCung);
    }

    [Fact]
    public async Task DiemTongKet_GiangVienKhongDuocKhoaDiem_Tra403()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien1(c))
                .KhoaAsync(ban.MaDiem, new KhoaDiemRequest()));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_ResolvePhien_ChiTinhPhienChinh()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        // Phiên phụ cùng SV+đợt nhưng GV khác phụ trách — resolve điểm phải bỏ qua phiên phụ.
        c.Db.PhienOjts.Add(new PhienOjt
        {
            MaDot = BoiCanh.MaDot,
            MaSinhVien = c.SinhVien1.Id,
            MaDoanhNghiep = c.Phien1.MaDoanhNghiep,
            MaGiangVien = c.GiangVien2.Id,
            TrangThai = TrangThaiPhienOjt.DangThucTap,
            LaPhienChinh = false
        });
        await c.Db.SaveChangesAsync();

        // GV2 chỉ phụ trách phiên phụ → sửa điểm bị 404 như truy cập chéo.
        var loi = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien2(c)).DieuChinhAsync(ban.MaDiem,
                new DieuChinhDiemRequest { DiemTongDieuChinh = 50m, LyDoSuaDiem = "Sửa lén" }));
        Assert.Equal(404, loi.StatusCode);

        // GV1 của phiên chính sửa được.
        var kq = await TaoDiemTongKetService(c, GiangVien1(c)).DieuChinhAsync(ban.MaDiem,
            new DieuChinhDiemRequest { DiemTongDieuChinh = 50m, LyDoSuaDiem = "Điều chỉnh hợp lệ" });
        Assert.Equal(50m, kq.DiemCuoiCung);
    }

    [Fact]
    public async Task DiemTongKet_GiaoVuKhongDuocKhoaDiem_Tra403()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, QuanLy())
                .KhoaAsync(ban.MaDiem, new KhoaDiemRequest()));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_GiangVienKiemNhiemTruongKhoa_KhoaDuoc()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var kiemNhiem = new FakeCurrentUser
        {
            MaNguoiDung = c.NguoiDungGv1.Id,
            VaiTro = VaiTro.GiangVien,
            VaiTroPhu = VaiTro.LanhDaoKhoa
        };

        var khoa = await TaoDiemTongKetService(c, kiemNhiem)
            .KhoaAsync(ban.MaDiem, new KhoaDiemRequest());

        Assert.Equal(TrangThaiKhoaDiem.DaKhoa, khoa.TrangThaiKhoa);
    }

    // -------------------------------------------------------------------
    // Đợt 3A — trọng số động + nhập điểm thành phần + hạn nộp điểm
    // -------------------------------------------------------------------
    private static async Task<List<DotThanhPhanDiem>> ThemCauHinhThanhPhanAsync(
        BoiCanh c, params (string Ten, string Loai, int TrongSo)[] cacThanhPhan)
    {
        var ds = new List<DotThanhPhanDiem>();
        var thuTu = 1;
        foreach (var (ten, loai, trongSo) in cacThanhPhan)
        {
            var tp = new DotThanhPhanDiem
            {
                MaDot = BoiCanh.MaDot,
                TenThanhPhan = ten,
                LoaiNguoiCham = loai,
                TrongSo = trongSo,
                ThuTu = thuTu++
            };
            c.Db.DotThanhPhanDiems.Add(tp);
            ds.Add(tp);
        }

        await c.Db.SaveChangesAsync();
        return ds;
    }

    [Fact]
    public void TinhTuDongTuThanhPhan_CacTruongHopGomNull()
    {
        // Mặc định 30/70 như công thức cũ.
        Assert.Equal(87.00m, XepLoaiDiem.TinhDiemTuDongTuThanhPhan(new[] { (30, (decimal?)80m), (70, (decimal?)90m) }));
        Assert.Equal(87.00m, XepLoaiDiem.TinhDiemTuDong(80m, 90m, 30, 70));
        Assert.Null(XepLoaiDiem.TinhDiemTuDongTuThanhPhan(new[] { (30, (decimal?)null), (70, (decimal?)90m) }));
        Assert.Null(XepLoaiDiem.TinhDiemTuDongTuThanhPhan(new[] { (30, (decimal?)80m), (70, (decimal?)null) }));
        Assert.Null(XepLoaiDiem.TinhDiemTuDong(null, null, 30, 70));

        // Động 30/30/20/20: 80*.3 + 90*.3 + 60*.2 + 70*.2 = 77.
        Assert.Equal(77.00m, XepLoaiDiem.TinhDiemTuDongTuThanhPhan(new[]
        {
            (30, (decimal?)80m), (30, (decimal?)90m), (20, (decimal?)60m), (20, (decimal?)70m)
        }));
        Assert.Null(XepLoaiDiem.TinhDiemTuDongTuThanhPhan(new[]
        {
            (30, (decimal?)80m), (30, (decimal?)90m), (20, (decimal?)null), (20, (decimal?)70m)
        }));
    }

    [Fact]
    public async Task Chot_ThieuThanhPhanTuyChinh_DiemTongNull_XepI()
    {
        await using var c = await BoiCanh.TaoAsync();
        await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("Hội đồng", LoaiNguoiChamDiem.HoiDong, 20),
            ("Trưởng bộ môn", LoaiNguoiChamDiem.TruongBoMon, 20));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        Assert.Null(ban.DiemTongTuDong);
        Assert.Equal(XepLoai.I, ban.XepLoai);
        Assert.Equal(4, ban.DiemThanhPhan.Count);
        Assert.Equal(80m, ban.DiemThanhPhan.Single(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.DoanhNghiep).Diem);
        Assert.Equal(90m, ban.DiemThanhPhan.Single(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.GiangVienHD).Diem);
        Assert.Null(ban.DiemThanhPhan.Single(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.HoiDong).Diem);
    }

    [Fact]
    public async Task NhapThanhPhan_MaTranQuyenVaTinhLaiTong()
    {
        await using var c = await BoiCanh.TaoAsync();
        var cacTp = await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("GVHD chấm bổ sung", LoaiNguoiChamDiem.GiangVienHD, 10),
            ("Hội đồng", LoaiNguoiChamDiem.HoiDong, 20),
            ("Trưởng bộ môn", LoaiNguoiChamDiem.TruongBoMon, 10));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });
        var service = TaoDiemTongKetService(c, GiangVien1(c));

        // Thành phần lõi đầu → 422; hội đồng → 422.
        var exCore = await Assert.ThrowsAsync<AppException>(() =>
            service.NhapThanhPhanAsync(ban.MaDiem, cacTp[0].Id, new NhapThanhPhanRequest { Diem = 50m }));
        Assert.Equal(422, exCore.StatusCode);
        Assert.Contains("rubric", exCore.Message);

        var exHd = await Assert.ThrowsAsync<AppException>(() =>
            service.NhapThanhPhanAsync(ban.MaDiem, cacTp[3].Id, new NhapThanhPhanRequest { Diem = 50m }));
        Assert.Equal(422, exHd.StatusCode);
        Assert.Contains("hội đồng", exHd.Message);

        // SV → 403; GV không phụ trách phiên chính nhập GVHD thứ 2 → 404.
        var exSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, SinhVien1(c)).NhapThanhPhanAsync(ban.MaDiem, cacTp[4].Id,
                new NhapThanhPhanRequest { Diem = 50m }));
        Assert.Equal(403, exSv.StatusCode);

        var exGvKhac = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien2(c)).NhapThanhPhanAsync(ban.MaDiem, cacTp[2].Id,
                new NhapThanhPhanRequest { Diem = 50m }));
        Assert.Equal(404, exGvKhac.StatusCode);

        // GVHD phụ trách nhập thành phần GVHD thứ 2; TBM nhập thành phần của mình.
        await service.NhapThanhPhanAsync(ban.MaDiem, cacTp[2].Id, new NhapThanhPhanRequest { Diem = 60m });
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        await TaoDiemTongKetService(c, tBM).NhapThanhPhanAsync(ban.MaDiem, cacTp[4].Id,
            new NhapThanhPhanRequest { Diem = 70m });

        // Vẫn thiếu hội đồng → tổng null; danh sách hiển thị đủ điểm đã nhập.
        var chiTiet = await TaoDiemTongKetService(c, GiangVien1(c)).ChiTietAsync(ban.MaDiem);
        Assert.Null(chiTiet.DiemTongTuDong);
        Assert.Equal(60m, chiTiet.DiemThanhPhan.Single(t => t.MaThanhPhan == cacTp[2].Id).Diem);
        Assert.Equal(70m, chiTiet.DiemThanhPhan.Single(t => t.MaThanhPhan == cacTp[4].Id).Diem);
    }

    [Fact]
    public async Task NhapThanhPhan_DuThanhPhan_TinhDungTongVaXepLoai()
    {
        await using var c = await BoiCanh.TaoAsync();
        var cacTp = await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("GVHD chấm bổ sung", LoaiNguoiChamDiem.GiangVienHD, 10),
            ("Trưởng bộ môn", LoaiNguoiChamDiem.TruongBoMon, 30));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        await TaoDiemTongKetService(c, GiangVien1(c)).NhapThanhPhanAsync(ban.MaDiem, cacTp[2].Id,
            new NhapThanhPhanRequest { Diem = 60m });
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var kq = await TaoDiemTongKetService(c, tBM).NhapThanhPhanAsync(ban.MaDiem, cacTp[3].Id,
            new NhapThanhPhanRequest { Diem = 70m });

        // 80*.3 + 90*.3 + 60*.1 + 70*.3 = 78 -> B.
        Assert.Equal(78.00m, kq.DiemTongTuDong);
        Assert.Equal(XepLoai.B, kq.XepLoai);
    }

    [Fact]
    public async Task NhapThanhPhan_KhoiPhucBanGhiDaXoaMem()
    {
        await using var c = await BoiCanh.TaoAsync();
        var cacTp = await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 50),
            ("Trưởng bộ môn", LoaiNguoiChamDiem.TruongBoMon, 50));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        await TaoDiemTongKetService(c, tBM).NhapThanhPhanAsync(ban.MaDiem, cacTp[1].Id,
            new NhapThanhPhanRequest { Diem = 60m });

        var row = await c.Db.DiemThanhPhans.SingleAsync();
        row.DaXoa = true;
        await c.Db.SaveChangesAsync();

        await TaoDiemTongKetService(c, tBM).NhapThanhPhanAsync(ban.MaDiem, cacTp[1].Id,
            new NhapThanhPhanRequest { Diem = 75m });

        var tatCa = await c.Db.DiemThanhPhans.IgnoreQueryFilters().ToListAsync();
        var rowSau = Assert.Single(tatCa);
        Assert.False(rowSau.DaXoa);
        Assert.Equal(75m, rowSau.Diem);
    }

    [Fact]
    public async Task QuaHanNopDiem_ChamVaNhapThanhPhan_Tra409()
    {
        await using var c = await BoiCanh.TaoAsync();
        var cacTp = await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 50),
            ("Trưởng bộ môn", LoaiNguoiChamDiem.TruongBoMon, 50));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        c.Dot.HanNopDiem = DateTime.UtcNow.AddDays(-1);
        await c.Db.SaveChangesAsync();

        var exCham = await Assert.ThrowsAsync<AppException>(() =>
            TaoDanhGiaSanPhamService(c, GiangVien1(c)).ChamAsync(ChamRequest(c, c.Phien1, c.RubricGv, 8m, 8m, 8m, 8m)));
        Assert.Equal(409, exCham.StatusCode);

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var exNhap = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, tBM).NhapThanhPhanAsync(ban.MaDiem, cacTp[1].Id,
                new NhapThanhPhanRequest { Diem = 70m }));
        Assert.Equal(409, exNhap.StatusCode);
    }

    [Fact]
    public async Task SuaPhieuDn_CapNhatNgayDiemTongTuDong()
    {
        await using var c = await BoiCanh.TaoAsync();
        var chamDn = await TaoDanhGiaThucTapService(c, Mentor1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 8m, 8m, 8m));
        await TaoDanhGiaSanPhamService(c, GiangVien1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricGv, 9m, 9m, 9m, 9m));

        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });
        Assert.Equal(87.00m, ban.DiemTongTuDong);

        await TaoDanhGiaThucTapService(c, Mentor1(c)).SuaAsync(chamDn.MaDanhGia,
            new SuaDiemRequest
            {
                MaBoRubric = c.RubricDn.Id,
                DiemChiTiet = DiemTheoRubric(c.RubricDn, 10m, 10m, 10m, 10m)
            });

        var banSau = await c.Db.DiemTongKets.AsNoTracking().FirstAsync(x => x.Id == ban.MaDiem);
        Assert.Equal(93.00m, banSau.DiemTong);
    }

    [Fact]
    public async Task DiemTongKet_DaKhoa_KhongChotLai()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, GiangVien1(c));
        var ban = await service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        await TaoDiemTongKetService(c, TruongKhoa()).KhoaAsync(ban.MaDiem, new KhoaDiemRequest());

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DiemTongKet_MoKhoa_GhiAuditVaChoPhepSuaLai()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, GiangVien1(c));
        var ban = await service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var quanLy = TaoDiemTongKetService(c, TruongKhoa());
        await quanLy.KhoaAsync(ban.MaDiem, new KhoaDiemRequest());

        var mo = await quanLy.MoKhoaAsync(ban.MaDiem, new KhoaDiemRequest { GhiChu = "Sửa điểm" });
        Assert.Equal(TrangThaiKhoaDiem.ChuaKhoa, mo.TrangThaiKhoa);
        Assert.Contains(c.Audit.DaGhi, x => x.HanhDong == HanhDong.MoHan);

        var chotLai = await service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });
        Assert.Equal(87.00m, chotLai.DiemCuoiCung);
    }

    [Fact]
    public async Task DiemTongKet_Dashboard_TongHopDung()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, QuanLy());
        await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var dashboard = await service.DashboardAsync(BoiCanh.MaDot);

        Assert.Equal(2, dashboard.TongSinhVien);
        Assert.Equal(1, dashboard.DaChot);
        Assert.Equal(1, dashboard.ChuaChot);
        Assert.Equal(87.00m, dashboard.DiemTrungBinh);
        Assert.Equal(1, dashboard.SoDat);
        Assert.Equal(100m, dashboard.TyLeDat);
        Assert.Equal(1, dashboard.DanhSachXepLoai.Single(x => x.XepLoai == XepLoai.A).SoLuong);
        Assert.Equal(2, dashboard.DanhSachDoanhNghiep.Count);
    }

    [Fact]
    public async Task DiemTongKet_XuatCsv_CoBomUtf8VaDuCot()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, QuanLy());
        await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var kq = await service.XuatCsvAsync(BoiCanh.MaDot);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, kq.NoiDung.Take(3).ToArray());

        var noiDung = System.Text.Encoding.UTF8.GetString(kq.NoiDung.Skip(3).ToArray());
        Assert.Contains("Ma sinh vien", noiDung);
        Assert.Contains("SV0001", noiDung);
        Assert.Contains("87.00", noiDung);
        Assert.EndsWith(".csv", kq.TenFile);
    }

    // -------------------------------------------------------------------
    // Bối cảnh & helper
    // -------------------------------------------------------------------

    private sealed class BoiCanh : IAsyncDisposable
    {
        public const string MaDot = "ffffffff-0000-0000-0000-0000000000a1";

        public required AppDbContext Db { get; init; }
        public required FakeAuditLogger Audit { get; init; }

        public required NguoiDung NguoiDungSv1 { get; init; }
        public required NguoiDung NguoiDungGv1 { get; init; }
        public required NguoiDung NguoiDungGv2 { get; init; }
        public required NguoiDung NguoiDungNv1 { get; init; }
        public required NguoiDung NguoiDungNv2 { get; init; }

        public required SinhVien SinhVien1 { get; init; }
        public required GiangVien GiangVien1 { get; init; }
        public required GiangVien GiangVien2 { get; init; }
        public required NhanVienDn NhanVien1 { get; init; }
        public required NhanVienDn NhanVien2 { get; init; }

        public required DotOjt Dot { get; init; }
        public required PhienOjt Phien1 { get; init; }
        public required PhienOjt Phien2 { get; init; }

        public required BoRubric RubricDn { get; init; }
        public required BoRubric RubricGv { get; init; }

        public ValueTask DisposeAsync() => Db.DisposeAsync();

        public static async Task<BoiCanh> TaoAsync()
        {
            var db = TestSupport.TaoDb();

            var nguoiDungSv1 = TaoNguoiDung("Sinh viên 1", "sv0001@sv.ute.udn.vn", VaiTro.SinhVien);
            var nguoiDungSv2 = TaoNguoiDung("Sinh viên 2", "sv0002@sv.ute.udn.vn", VaiTro.SinhVien);
            var nguoiDungGv1 = TaoNguoiDung("Giảng viên 1", "gv0001@gv.ute.udn.vn", VaiTro.GiangVien);
            var nguoiDungGv2 = TaoNguoiDung("Giảng viên 2", "gv0002@gv.ute.udn.vn", VaiTro.GiangVien);
            var nguoiDungNv1 = TaoNguoiDung("Mentor 1", "mentor1@gmail.com", VaiTro.NhanVienDN);
            var nguoiDungNv2 = TaoNguoiDung("Mentor 2", "mentor2@gmail.com", VaiTro.NhanVienDN);

            db.NguoiDungs.AddRange(
                nguoiDungSv1, nguoiDungSv2, nguoiDungGv1, nguoiDungGv2, nguoiDungNv1, nguoiDungNv2);

            var sinhVien1 = new SinhVien
            {
                MaNguoiDung = nguoiDungSv1.Id,
                MaSoSinhVien = "SV0001",
                Lop = "20TCLC1",
                NganhHoc = "Công nghệ phần mềm"
            };
            var sinhVien2 = new SinhVien
            {
                MaNguoiDung = nguoiDungSv2.Id,
                MaSoSinhVien = "SV0002",
                Lop = "20TCLC2",
                NganhHoc = "Công nghệ phần mềm"
            };
            db.SinhViens.AddRange(sinhVien1, sinhVien2);

            var giangVien1 = new GiangVien
            {
                MaNguoiDung = nguoiDungGv1.Id,
                MaSoGiangVien = "GV0001"
            };
            var giangVien2 = new GiangVien
            {
                MaNguoiDung = nguoiDungGv2.Id,
                MaSoGiangVien = "GV0002"
            };
            db.GiangViens.AddRange(giangVien1, giangVien2);

            var doanhNghiep1 = new DoanhNghiep { TenDoanhNghiep = "Công ty A", MaSoThue = "0100000001" };
            var doanhNghiep2 = new DoanhNghiep { TenDoanhNghiep = "Công ty B", MaSoThue = "0100000002" };
            db.DoanhNghieps.AddRange(doanhNghiep1, doanhNghiep2);

            var nhanVien1 = new NhanVienDn
            {
                MaDoanhNghiep = doanhNghiep1.Id,
                MaNguoiDung = nguoiDungNv1.Id
            };
            var nhanVien2 = new NhanVienDn
            {
                MaDoanhNghiep = doanhNghiep2.Id,
                MaNguoiDung = nguoiDungNv2.Id
            };
            db.NhanVienDns.AddRange(nhanVien1, nhanVien2);

            var dot = new DotOjt
            {
                Id = MaDot,
                TenDot = "Đợt thực tập test",
                HocKy = "HK1",
                NamHoc = "2026-2027",
                NgayBatDau = new DateOnly(2026, 1, 1),
                NgayKetThuc = new DateOnly(2026, 5, 31),
                TrongSoDiemDoanhNghiep = 30,
                TrongSoGiangVien = 70,
                TrangThai = TrangThaiDotOjt.DangDienRa
            };
            db.DotOjts.Add(dot);

            var phien1 = new PhienOjt
            {
                MaDot = dot.Id,
                MaSinhVien = sinhVien1.Id,
                MaDoanhNghiep = doanhNghiep1.Id,
                MaNhanVien = nhanVien1.Id,
                MaGiangVien = giangVien1.Id,
                TrangThai = TrangThaiPhienOjt.DangThucTap
            };
            var phien2 = new PhienOjt
            {
                MaDot = dot.Id,
                MaSinhVien = sinhVien2.Id,
                MaDoanhNghiep = doanhNghiep2.Id,
                MaNhanVien = nhanVien2.Id,
                MaGiangVien = giangVien2.Id,
                TrangThai = TrangThaiPhienOjt.DangThucTap
            };
            db.PhienOjts.AddRange(phien1, phien2);

            var rubricDn = new BoRubric
            {
                MaDot = dot.Id,
                Loai = LoaiRubric.DoanhNghiep,
                TenBo = "Rubric doanh nghiệp",
                TrangThai = TrangThaiBoRubric.DangHoatDong
            };
            rubricDn.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Thái độ", TrongSo = 20, ThuTu = 1 });
            rubricDn.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Kỹ năng", TrongSo = 40, ThuTu = 2 });
            rubricDn.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Kết quả", TrongSo = 30, ThuTu = 3 });
            rubricDn.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Kỹ năng mềm", TrongSo = 10, ThuTu = 4 });

            var rubricGv = new BoRubric
            {
                MaDot = dot.Id,
                Loai = LoaiRubric.GiangVien,
                TenBo = "Rubric giảng viên",
                TrangThai = TrangThaiBoRubric.DangHoatDong
            };
            rubricGv.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Báo cáo", TrongSo = 50, ThuTu = 1 });
            rubricGv.TieuChis.Add(new TieuChiRubric { TenTieuChi = "Bảo vệ", TrongSo = 50, ThuTu = 2 });

            db.BoRubrics.AddRange(rubricDn, rubricGv);

            await db.SaveChangesAsync();

            return new BoiCanh
            {
                Db = db,
                Audit = new FakeAuditLogger(),
                NguoiDungSv1 = nguoiDungSv1,
                NguoiDungGv1 = nguoiDungGv1,
                NguoiDungGv2 = nguoiDungGv2,
                NguoiDungNv1 = nguoiDungNv1,
                NguoiDungNv2 = nguoiDungNv2,
                SinhVien1 = sinhVien1,
                GiangVien1 = giangVien1,
                GiangVien2 = giangVien2,
                NhanVien1 = nhanVien1,
                NhanVien2 = nhanVien2,
                Dot = dot,
                Phien1 = phien1,
                Phien2 = phien2,
                RubricDn = rubricDn,
                RubricGv = rubricGv
            };
        }

        private static NguoiDung TaoNguoiDung(string hoTen, string email, string vaiTro) => new()
        {
            HoTen = hoTen,
            Email = email,
            VaiTro = vaiTro,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            PhaiDoiMatKhau = false
        };
    }

    // -------------------------------------------------------------------
    // Khởi tạo service & dữ liệu phụ trợ
    // -------------------------------------------------------------------
    private static RubricService TaoRubricService(BoiCanh c, FakeCurrentUser user)
        => new(c.Db, user, c.Audit);

    private static DanhGiaThucTapService TaoDanhGiaThucTapService(BoiCanh c, FakeCurrentUser user)
        => new(c.Db, user, c.Audit);

    private static DanhGiaSanPhamService TaoDanhGiaSanPhamService(BoiCanh c, FakeCurrentUser user)
        => new(c.Db, user, c.Audit);

    private static DiemTongKetService TaoDiemTongKetService(BoiCanh c, FakeCurrentUser user)
        => new(c.Db, user, c.Audit, new FakeThongBaoNotifier());

    private static FakeCurrentUser QuanLy() => new()
    {
        MaNguoiDung = "00000000-0000-0000-0000-00000000admi",
        VaiTro = VaiTro.GiaoVu
    };

    /// <summary>Trưởng bộ môn — vai trò xác nhận/xoá phiếu đánh giá.</summary>
    private static FakeCurrentUser VanHanh() => new()
    {
        MaNguoiDung = "00000000-0000-0000-0000-00000000vanha",
        VaiTro = VaiTro.TrungBoMon
    };

    /// <summary>Trưởng khoa — vai trò được khóa/mở khóa điểm (Đợt 0).</summary>
    private static FakeCurrentUser TruongKhoa() => new()
    {
        MaNguoiDung = "00000000-0000-0000-0000-00000000lk01",
        VaiTro = VaiTro.LanhDaoKhoa
    };

    private static FakeCurrentUser Mentor1(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungNv1.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    private static FakeCurrentUser Mentor2(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungNv2.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    private static FakeCurrentUser GiangVien1(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungGv1.Id,
        VaiTro = VaiTro.GiangVien
    };

    private static FakeCurrentUser GiangVien2(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungGv2.Id,
        VaiTro = VaiTro.GiangVien
    };

    private static FakeCurrentUser SinhVien1(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungSv1.Id,
        VaiTro = VaiTro.SinhVien
    };

    private static ChamDiemRequest ChamRequest(BoiCanh c, PhienOjt phien, BoRubric rubric, params decimal[] diems)
        => new()
        {
            MaPhien = phien.Id,
            MaBoRubric = rubric.Id,
            DiemChiTiet = DiemTheoRubric(rubric, diems),
            NhanXet = "Nhận xét test"
        };

    private static List<DiemTieuChiRequest> DiemTheoRubric(BoRubric rubric, params decimal[] diems)
    {
        var tieuChis = rubric.TieuChis.OrderBy(t => t.ThuTu).ToList();
        return tieuChis
            .Select((t, i) => new DiemTieuChiRequest { MaTieuChi = t.Id, Diem = diems[i] })
            .ToList();
    }

    private static async Task TaoHaiPhieuChamAsync(BoiCanh c, decimal diemThucTap, decimal diemSanPham)
    {
        c.Db.DanhGiaThucTaps.Add(new DanhGiaThucTap
        {
            MaPhien = c.Phien1.Id,
            MaBoRubric = c.RubricDn.Id,
            MaNhanVienCham = c.NhanVien1.Id,
            DiemTong = diemThucTap,
            NhanXet = "Doanh nghiệp chấm",
            TrangThai = TrangThaiDanhGia.DaCham,
            NgayCham = DateTime.UtcNow
        });

        c.Db.DanhGiaSanPhams.Add(new DanhGiaSanPham
        {
            MaPhien = c.Phien1.Id,
            MaBoRubric = c.RubricGv.Id,
            MaGiangVienCham = c.GiangVien1.Id,
            DiemTong = diemSanPham,
            NhanXet = "Giảng viên chấm",
            TrangThai = TrangThaiDanhGia.DaCham,
            NgayCham = DateTime.UtcNow
        });

        await c.Db.SaveChangesAsync();
    }

    // -------------------------------------------------------------------
    // Đợt 3B — hội đồng, feedback, xuất Excel, thống kê
    // -------------------------------------------------------------------
    private static HoiDongService TaoHoiDongService(BoiCanh c, FakeCurrentUser user, FakeThongBaoNotifier? notifier = null)
        => new(c.Db, user, c.Audit, notifier ?? new FakeThongBaoNotifier());

    private static async Task<GiangVien> ThemGiangVienThu3Async(BoiCanh c)
    {
        var nguoiDung = new NguoiDung
        {
            HoTen = "Giảng viên 3",
            Email = "gv0003@gv.ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            PhaiDoiMatKhau = false
        };
        c.Db.NguoiDungs.Add(nguoiDung);
        await c.Db.SaveChangesAsync();

        var gv = new GiangVien { MaNguoiDung = nguoiDung.Id, MaSoGiangVien = "GV0003" };
        c.Db.GiangViens.Add(gv);
        await c.Db.SaveChangesAsync();
        return gv;
    }

    private static FakeCurrentUser GiangVienNguoiDung(NguoiDung nguoiDung) => new()
    {
        MaNguoiDung = nguoiDung.Id,
        VaiTro = VaiTro.GiangVien
    };

    private static async Task DangKyDotAsync(BoiCanh c, SinhVien sv)
    {
        c.Db.DangKyMons.Add(new DangKyMon
        {
            MaDot = BoiCanh.MaDot,
            MaSinhVien = sv.Id,
            MaHocPhan = "hp-1",
            TrangThai = TrangThaiDangKyMon.DaDangKy
        });
        await c.Db.SaveChangesAsync();
    }

    private static async Task<(List<DotThanhPhanDiem> CacTp, HoiDongResponse Hd, DiemTongKetResponse Ban)>
        ChuanBiHoiDongAsync(BoiCanh c, params GiangVien[] cacThanhVien)
    {
        var cacTp = await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("Hội đồng", LoaiNguoiChamDiem.HoiDong, 40));
        await DangKyDotAsync(c, c.SinhVien1);

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var hd = await TaoHoiDongService(c, tBM).TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "Hội đồng 1",
            MaCacGiangVien = cacThanhVien.Select(g => g.Id).ToList()
        });
        await TaoHoiDongService(c, tBM).GanSinhVienAsync(hd.MaHoiDong,
            new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { c.SinhVien1.Id } });

        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });
        return (cacTp, hd, ban);
    }

    [Fact]
    public async Task DanhSachGiangVienChon_TBMVaKiemNhiem_GoiDuoc_GiaoVuVaSv_403()
    {
        await using var c = await BoiCanh.TaoAsync();

        // GV đã khóa tài khoản không được đưa vào ô chọn.
        var gvKhoaUser = new NguoiDung
        {
            HoTen = "Giảng viên bị khóa",
            Email = "gvkhoa@gv.ute.udn.vn",
            VaiTro = VaiTro.GiangVien,
            TrangThai = TrangThaiNguoiDung.DaKhoa,
            PhaiDoiMatKhau = false
        };
        c.Db.NguoiDungs.Add(gvKhoaUser);
        await c.Db.SaveChangesAsync();
        c.Db.GiangViens.Add(new GiangVien { MaNguoiDung = gvKhoaUser.Id, MaSoGiangVien = "GVKHOA" });
        await c.Db.SaveChangesAsync();

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var ds = await TaoHoiDongService(c, tBM).DanhSachGiangVienChonAsync();

        Assert.Contains(ds, g => g.MaGiangVien == c.GiangVien1.Id);
        Assert.Contains(ds, g => g.MaGiangVien == c.GiangVien2.Id);
        Assert.DoesNotContain(ds, g => g.Email == "gvkhoa@gv.ute.udn.vn");
        Assert.DoesNotContain(ds, g => g.Email.Contains("@sv.ute.udn.vn"));
        // Đúng loại mã FK giang_vien mà maCacGiangVien của POST /hoi-dong đang nhận (đối chiếu hồ sơ thật).
        Assert.All(ds, g => Assert.Contains(c.Db.GiangViens, gv => gv.Id == g.MaGiangVien && gv.MaNguoiDung == g.MaNguoiDung));

        var kiemNhiem = new FakeCurrentUser
        {
            VaiTro = VaiTro.GiangVien,
            VaiTroPhu = VaiTro.TrungBoMon
        };
        var dsKiemNhiem = await TaoHoiDongService(c, kiemNhiem).DanhSachGiangVienChonAsync();
        Assert.Equal(ds.Count, dsKiemNhiem.Count);

        var exGiaoVu = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, QuanLy()).DanhSachGiangVienChonAsync());
        Assert.Equal(403, exGiaoVu.StatusCode);

        var exSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, SinhVien1(c)).DanhSachGiangVienChonAsync());
        Assert.Equal(403, exSv.StatusCode);
    }

    [Fact]
    public async Task TaoHoiDong_GvKhongTonTaiVaRongVaTrungTen_Tra422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var service = TaoHoiDongService(c, tBM);

        var exSaiMa = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ X",
            MaCacGiangVien = new List<string> { "khong-ton-tai" }
        }));
        Assert.Equal(422, exSaiMa.StatusCode);

        var exRong = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ X",
            MaCacGiangVien = new List<string>()
        }));
        Assert.Equal(422, exRong.StatusCode);

        await service.TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ trùng",
            MaCacGiangVien = new List<string> { c.GiangVien1.Id }
        });
        var exTrung = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ trùng",
            MaCacGiangVien = new List<string> { c.GiangVien2.Id }
        }));
        Assert.Equal(422, exTrung.StatusCode);
    }

    [Fact]
    public async Task ThemHangLoatHoiDong_Tao2HoiDongKemSv_ThongBaoGvThanhVien()
    {
        await using var c = await BoiCanh.TaoAsync();
        await DangKyDotAsync(c, c.SinhVien1);
        var sv2 = await c.Db.SinhViens.FirstAsync(s => s.MaSoSinhVien == "SV0002");
        await DangKyDotAsync(c, sv2);

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var notifier = new FakeThongBaoNotifier();
        var kq = await TaoHoiDongService(c, tBM, notifier).ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            CacHoiDong = new List<HangMucTaoHoiDong>
            {
                new()
                {
                    TenHoiDong = "Hội đồng A",
                    Phong = "P101",
                    MaCacGiangVien = new List<string> { c.GiangVien1.Id },
                    MaCacSinhVien = new List<string> { c.SinhVien1.Id }
                },
                new()
                {
                    TenHoiDong = "Hội đồng B",
                    MaCacGiangVien = new List<string> { c.GiangVien2.Id },
                    MaCacSinhVien = new List<string> { sv2.Id }
                }
            }
        });

        Assert.Equal(2, kq.Count);
        Assert.Contains(kq, h => h.TenHoiDong == "Hội đồng A" && h.TongSinhVien == 1 && h.TongThanhVien == 1);
        Assert.Contains(kq, h => h.TenHoiDong == "Hội đồng B" && h.TongSinhVien == 1);
        Assert.Equal(2, await c.Db.HoiDongs.CountAsync());
        Assert.Contains(notifier.DaGui, x => x.MaNguoiDung == c.GiangVien1.MaNguoiDung);
        Assert.Contains(notifier.DaGui, x => x.MaNguoiDung == c.GiangVien2.MaNguoiDung);
        Assert.Equal(2, c.Audit.DaGhi.Count(x => x.HanhDong == HanhDong.Them && x.TenBang == TenBang.HoiDong));
    }

    [Fact]
    public async Task ThemHangLoatHoiDong_GvTrungGiuaHaiHoiDong_422VaKhongTaoGi()
    {
        await using var c = await BoiCanh.TaoAsync();
        await DangKyDotAsync(c, c.SinhVien1);
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, tBM).ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                CacHoiDong = new List<HangMucTaoHoiDong>
                {
                    new() { TenHoiDong = "Hội đồng A", MaCacGiangVien = new List<string> { c.GiangVien1.Id } },
                    new() { TenHoiDong = "Hội đồng B", MaCacGiangVien = new List<string> { c.GiangVien1.Id } }
                }
            }));

        Assert.Equal(422, ex.StatusCode);
        Assert.Contains("Giảng viên 1", ex.Message);
        Assert.Equal(0, await c.Db.HoiDongs.CountAsync());
    }

    [Fact]
    public async Task ThemHangLoatHoiDong_SvChuaDangKyVaSvDaThuocHdKhacVaTenTrung_422()
    {
        await using var c = await BoiCanh.TaoAsync();
        await DangKyDotAsync(c, c.SinhVien1);
        var sv2 = await c.Db.SinhViens.FirstAsync(s => s.MaSoSinhVien == "SV0002");
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var service = TaoHoiDongService(c, tBM);

        // Hội đồng sẵn có để SV1 thuộc sẵn + tên "Hội đồng có sẵn".
        var hdCu = await service.TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "Hội đồng có sẵn",
            MaCacGiangVien = new List<string> { c.GiangVien1.Id }
        });
        await service.GanSinhVienAsync(hdCu.MaHoiDong,
            new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { c.SinhVien1.Id } });

        // SV2 chưa đăng ký đợt + SV1 đã thuộc hội đồng khác → 422 gộp, không tạo thêm.
        var exSv = await Assert.ThrowsAsync<AppException>(() =>
            service.ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                CacHoiDong = new List<HangMucTaoHoiDong>
                {
                    new()
                    {
                        TenHoiDong = "Hội đồng mới",
                        MaCacGiangVien = new List<string> { c.GiangVien2.Id },
                        MaCacSinhVien = new List<string> { sv2.Id, c.SinhVien1.Id }
                    }
                }
            }));
        Assert.Equal(422, exSv.StatusCode);
        Assert.Contains("SV0002", exSv.Message);
        Assert.Contains("SV0001", exSv.Message);
        Assert.Equal(1, await c.Db.HoiDongs.CountAsync());

        // Tên trùng hội đồng sẵn có của đợt → 422.
        var exTen = await Assert.ThrowsAsync<AppException>(() =>
            service.ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                CacHoiDong = new List<HangMucTaoHoiDong>
                {
                    new() { TenHoiDong = "Hội đồng có sẵn", MaCacGiangVien = new List<string> { c.GiangVien2.Id } }
                }
            }));
        Assert.Equal(422, exTen.StatusCode);
        Assert.Equal(1, await c.Db.HoiDongs.CountAsync());

        // Tên trùng trong cùng request → 422.
        var gv3 = await ThemGiangVienThu3Async(c);
        var exTrungRequest = await Assert.ThrowsAsync<AppException>(() =>
            service.ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                CacHoiDong = new List<HangMucTaoHoiDong>
                {
                    new() { TenHoiDong = "Hội đồng trùng nhau", MaCacGiangVien = new List<string> { c.GiangVien2.Id } },
                    new() { TenHoiDong = "Hội đồng trùng nhau", MaCacGiangVien = new List<string> { gv3.Id } }
                }
            }));
        Assert.Equal(422, exTrungRequest.StatusCode);
        Assert.Equal(1, await c.Db.HoiDongs.CountAsync());
    }

    [Fact]
    public async Task ThemHangLoatHoiDong_GvThuongTao_403()
    {
        await using var c = await BoiCanh.TaoAsync();
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, GiangVien1(c)).ThemHangLoatAsync(new TaoHangLoatHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                CacHoiDong = new List<HangMucTaoHoiDong>
                {
                    new() { TenHoiDong = "Hội đồng A", MaCacGiangVien = new List<string> { c.GiangVien1.Id } }
                }
            }));
        Assert.Equal(403, ex.StatusCode);
        Assert.Equal(0, await c.Db.HoiDongs.CountAsync());
    }

    [Fact]
    public async Task HoiDong_TrungKhoa_DocDuocNhungKhongQuanTriDuoc()
    {
        await using var c = await BoiCanh.TaoAsync();
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);
        await TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 8m });

        var trungKhoa = new FakeCurrentUser { VaiTro = VaiTro.TrungKhoa };

        // Đọc danh sách hội đồng được (điều phối) và xem chi tiết điểm từng GV.
        var ds = await TaoHoiDongService(c, trungKhoa).DanhSachAsync(BoiCanh.MaDot);
        Assert.Contains(ds, h => h.MaHoiDong == hd.MaHoiDong);

        var chiTiet = await TaoDiemTongKetService(c, trungKhoa).XemDiemHoiDongAsync(ban.MaDiem);
        Assert.NotNull(chiTiet.DanhSachChiTiet);
        Assert.Contains(chiTiet.DanhSachChiTiet, d => d.Diem == 8m);

        // Quản trị vẫn bị chặn.
        var exTao = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, trungKhoa).TaoAsync(new TaoHoiDongRequest
            {
                MaDot = BoiCanh.MaDot,
                TenHoiDong = "HĐ Trưởng khoa tạo",
                MaCacGiangVien = new List<string> { c.GiangVien1.Id }
            }));
        Assert.Equal(403, exTao.StatusCode);
    }

    [Fact]
    public async Task XemPhieu_LanhDaoThuan_BiChan_GvKiemNhiemXemDuocPhieuCuaMinh()
    {
        await using var c = await BoiCanh.TaoAsync();
        var chamDn = await TaoDanhGiaThucTapService(c, Mentor1(c))
            .ChamAsync(ChamRequest(c, c.Phien1, c.RubricDn, 8m, 8m, 8m, 8m));

        // Lãnh đạo thuần: chi tiết bị chặn 404 ẩn tồn tại (đúng pattern truy cập chéo hiện hành),
        // danh sách rỗng.
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var ex404 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDanhGiaThucTapService(c, tBM).ChiTietAsync(chamDn.MaDanhGia));
        Assert.Equal(404, ex404.StatusCode);

        var dsLanhDao = await TaoDanhGiaThucTapService(c, tBM).DanhSachAsync(new DanhGiaQuery());
        Assert.Empty(dsLanhDao.Items);

        // GV kiêm nhiệm TBM vẫn xem phiếu của phiên mình phụ trách như GVHD bình thường.
        var gvKiemNhiem = new FakeCurrentUser
        {
            MaNguoiDung = c.NguoiDungGv1.Id,
            VaiTro = VaiTro.GiangVien,
            VaiTroPhu = VaiTro.TrungBoMon
        };
        var xem = await TaoDanhGiaThucTapService(c, gvKiemNhiem).ChiTietAsync(chamDn.MaDanhGia);
        Assert.Equal(chamDn.MaDanhGia, xem.MaDanhGia);
        var dsGv = await TaoDanhGiaThucTapService(c, gvKiemNhiem).DanhSachAsync(new DanhGiaQuery());
        Assert.Contains(dsGv.Items, x => x.MaDanhGia == chamDn.MaDanhGia);

        // GV khác vẫn 404 như cũ; mentor được gán vẫn xem được.
        var exGvKhac = await Assert.ThrowsAsync<AppException>(() =>
            TaoDanhGiaThucTapService(c, GiangVien2(c)).ChiTietAsync(chamDn.MaDanhGia));
        Assert.Equal(404, exGvKhac.StatusCode);

        var xemMentor = await TaoDanhGiaThucTapService(c, Mentor1(c)).ChiTietAsync(chamDn.MaDanhGia);
        Assert.Equal(chamDn.MaDanhGia, xemMentor.MaDanhGia);
    }

    [Fact]
    public async Task GanSinhVienHoiDong_ChuaDangKy_422_DaOThuOctKhac_422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var hd1 = await TaoHoiDongService(c, tBM).TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ 1",
            MaCacGiangVien = new List<string> { c.GiangVien1.Id }
        });
        var hd2 = await TaoHoiDongService(c, tBM).TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ 2",
            MaCacGiangVien = new List<string> { c.GiangVien2.Id }
        });

        // SV2 (của Phien2) chưa có đăng ký môn trong đợt.
        var sv2Id = c.Phien2.MaSinhVien;
        var exChuaDangKy = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, tBM).GanSinhVienAsync(hd1.MaHoiDong,
                new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { sv2Id } }));
        Assert.Equal(422, exChuaDangKy.StatusCode);

        await DangKyDotAsync(c, c.SinhVien1);
        await TaoHoiDongService(c, tBM).GanSinhVienAsync(hd1.MaHoiDong,
            new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { c.SinhVien1.Id } });

        var exDaThuocHdKhac = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, tBM).GanSinhVienAsync(hd2.MaHoiDong,
                new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { c.SinhVien1.Id } }));
        Assert.Equal(422, exDaThuocHdKhac.StatusCode);
    }

    [Fact]
    public async Task NhapDiemHoiDong_Blind_DuNguoi_TinhTrungBinhVaTong()
    {
        await using var c = await BoiCanh.TaoAsync();
        var gv3 = await ThemGiangVienThu3Async(c);
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2, gv3);
        _ = hd;

        var gv1Svc = TaoDiemTongKetService(c, GiangVien1(c));
        var sauGv1 = await gv1Svc.NhapDiemHoiDongAsync(ban.MaDiem, new NhapDiemHoiDongRequest { Diem = 7m });
        Assert.Equal(7m, sauGv1.DiemCuaToi);
        Assert.Equal(1, sauGv1.SoDaNhap);
        Assert.Equal(3, sauGv1.TongThanhVien);
        Assert.False(sauGv1.DaDu);
        Assert.Null(sauGv1.TrungBinh100);
        Assert.Null(sauGv1.DanhSachChiTiet);

        await TaoDiemTongKetService(c, GiangVien2(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 8m });

        // GV2 xem blind: chỉ thấy điểm của mình, chưa biết điểm GV1/GV3.
        var xemGv2 = await TaoDiemTongKetService(c, GiangVien2(c)).XemDiemHoiDongAsync(ban.MaDiem);
        Assert.Equal(8m, xemGv2.DiemCuaToi);
        Assert.Equal(2, xemGv2.SoDaNhap);
        Assert.False(xemGv2.DaDu);
        Assert.Null(xemGv2.DanhSachChiTiet);

        var gv3User = await c.Db.NguoiDungs.AsNoTracking().FirstAsync(n => n.Id == gv3.MaNguoiDung);
        var sauGv3 = await TaoDiemTongKetService(c, GiangVienNguoiDung(gv3User))
            .NhapDiemHoiDongAsync(ban.MaDiem, new NhapDiemHoiDongRequest { Diem = 9.5m });
        Assert.True(sauGv3.DaDu);
        Assert.Equal(81.67m, sauGv3.TrungBinh100);

        // diem_thanh_phan HoiDong = 81.67; tổng = 80*.3 + 90*.3 + 81.67*.4 = 83.67.
        var chiTiet = await TaoDiemTongKetService(c, GiangVien1(c)).ChiTietAsync(ban.MaDiem);
        Assert.Equal(81.67m, chiTiet.DiemThanhPhan.Single(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.HoiDong).Diem);
        Assert.Equal(83.67m, chiTiet.DiemTongTuDong);

        // GV sửa điểm của mình sau khi đủ -> TB cập nhật: (10+8+9.5)/3*10 = 91.67; tổng = 24+27+36.67 = 87.67.
        var sua = await gv1Svc.NhapDiemHoiDongAsync(ban.MaDiem, new NhapDiemHoiDongRequest { Diem = 10m });
        Assert.Equal(91.67m, sua.TrungBinh100);
        var chiTiet2 = await TaoDiemTongKetService(c, GiangVien1(c)).ChiTietAsync(ban.MaDiem);
        Assert.Equal(87.67m, chiTiet2.DiemTongTuDong);
    }

    [Fact]
    public async Task NhapDiemHoiDong_GvKhongThanhVien_404_QuaHanVaDaKhoa_409_DotKhongCoHD_422()
    {
        await using var c = await BoiCanh.TaoAsync();
        var (_, _, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);

        var gv3 = await ThemGiangVienThu3Async(c);
        var gv3User = await c.Db.NguoiDungs.AsNoTracking().FirstAsync(n => n.Id == gv3.MaNguoiDung);
        var ex404 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVienNguoiDung(gv3User)).NhapDiemHoiDongAsync(ban.MaDiem,
                new NhapDiemHoiDongRequest { Diem = 8m }));
        Assert.Equal(404, ex404.StatusCode);

        c.Dot.HanNopDiem = DateTime.UtcNow.AddDays(-1);
        await c.Db.SaveChangesAsync();
        var exHan = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
                new NhapDiemHoiDongRequest { Diem = 8m }));
        Assert.Equal(409, exHan.StatusCode);

        c.Dot.HanNopDiem = null;
        await c.Db.SaveChangesAsync();

        // Khóa trực tiếp bản ghi (KhoaAsync sẽ chặn vì xếp loại I khi thiếu điểm hội đồng).
        var banTracked = await c.Db.DiemTongKets.FirstAsync(x => x.Id == ban.MaDiem);
        banTracked.TrangThaiKhoa = TrangThaiKhoaDiem.DaKhoa;
        await c.Db.SaveChangesAsync();
        var exKhoa = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
                new NhapDiemHoiDongRequest { Diem = 8m }));
        Assert.Equal(409, exKhoa.StatusCode);
    }

    [Fact]
    public async Task NhapDiemHoiDong_DotKhongCoThanhPhanHoiDong_422()
    {
        await using var c = await BoiCanh.TaoAsync();
        await DangKyDotAsync(c, c.SinhVien1);
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var hd = await TaoHoiDongService(c, tBM).TaoAsync(new TaoHoiDongRequest
        {
            MaDot = BoiCanh.MaDot,
            TenHoiDong = "HĐ không cấu hình",
            MaCacGiangVien = new List<string> { c.GiangVien1.Id }
        });
        await TaoHoiDongService(c, tBM).GanSinhVienAsync(hd.MaHoiDong,
            new GanSinhVienHoiDongRequest { MaCacSinhVien = new List<string> { c.SinhVien1.Id } });
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        var ban = await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
                new NhapDiemHoiDongRequest { Diem = 8m }));
        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task SuaHoiDong_ThemGvMoi_TbCuBiXoaMemVaDiemTongTinhLai()
    {
        await using var c = await BoiCanh.TaoAsync();
        var gv3 = await ThemGiangVienThu3Async(c);
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        await TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 7m });
        await TaoDiemTongKetService(c, GiangVien2(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 8m });

        // Đủ 2 người: TB = (7+8)/2*10 = 75.00; tổng = 80*.3 + 90*.3 + 75*.4 = 81.00.
        var banTruoc = await c.Db.DiemTongKets.AsNoTracking().FirstAsync(x => x.Id == ban.MaDiem);
        Assert.Equal(81.00m, banTruoc.DiemTong);

        // Thêm GV3 -> chưa đủ lại: dòng TB cũ phải bị xoá mềm, diem_tong không còn TB cũ (thiếu thành phần -> NULL).
        await TaoHoiDongService(c, tBM).SuaAsync(hd.MaHoiDong, new SuaHoiDongRequest
        {
            TenHoiDong = hd.TenHoiDong,
            MaCacGiangVien = new List<string> { c.GiangVien1.Id, c.GiangVien2.Id, gv3.Id }
        });

        var dongTb = await c.Db.DiemThanhPhans.IgnoreQueryFilters()
            .FirstAsync(d => d.MaDiemTongKet == ban.MaDiem);
        Assert.True(dongTb.DaXoa);

        var banSau = await c.Db.DiemTongKets.AsNoTracking().FirstAsync(x => x.Id == ban.MaDiem);
        Assert.Null(banSau.DiemTong);
        Assert.Equal(XepLoai.I, banSau.XepLoai);

        var trangThai = await TaoDiemTongKetService(c, GiangVien1(c)).XemDiemHoiDongAsync(ban.MaDiem);
        Assert.False(trangThai.DaDu);
        Assert.Null(trangThai.TrungBinh100);

        // GV mới nhập 9.5 -> đủ lại với 3 thành viên: TB = (7+8+9.5)/3*10 = 81.67 được ghi lại (khôi phục dòng cũ).
        var gv3User = await c.Db.NguoiDungs.AsNoTracking().FirstAsync(n => n.Id == gv3.MaNguoiDung);
        var sauNhap = await TaoDiemTongKetService(c, GiangVienNguoiDung(gv3User))
            .NhapDiemHoiDongAsync(ban.MaDiem, new NhapDiemHoiDongRequest { Diem = 9.5m });
        Assert.True(sauNhap.DaDu);
        Assert.Equal(81.67m, sauNhap.TrungBinh100);

        var dongTbSau = await c.Db.DiemThanhPhans.IgnoreQueryFilters().SingleAsync();
        Assert.False(dongTbSau.DaXoa);
        Assert.Equal(81.67m, dongTbSau.Diem);
        Assert.Equal("Hội đồng (3 thành viên)", dongTbSau.GhiChu);
    }

    [Fact]
    public async Task SuaHoiDong_GoGvChuaNhap_DuTroLai_TbTuXuatHien()
    {
        await using var c = await BoiCanh.TaoAsync();
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);

        // Chỉ GV1 nhập (7) — chưa đủ vì GV2 chưa nhập.
        await TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 7m });
        var banTruoc = await c.Db.DiemTongKets.AsNoTracking().FirstAsync(x => x.Id == ban.MaDiem);
        Assert.Null(banTruoc.DiemTong);

        // Gỡ GV2 (chưa nhập) -> hội đồng còn 1 thành viên đã nhập -> đủ lại, TB = 70.00 tự xuất hiện.
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        await TaoHoiDongService(c, tBM).SuaAsync(hd.MaHoiDong, new SuaHoiDongRequest
        {
            TenHoiDong = hd.TenHoiDong,
            MaCacGiangVien = new List<string> { c.GiangVien1.Id }
        });

        var dongTb = await c.Db.DiemThanhPhans.AsNoTracking().SingleAsync();
        Assert.Equal(70.00m, dongTb.Diem);
        Assert.Equal("Hội đồng (1 thành viên)", dongTb.GhiChu);

        // Tổng = 80*.3 + 90*.3 + 70*.4 = 79.00.
        var banSau = await c.Db.DiemTongKets.AsNoTracking().FirstAsync(x => x.Id == ban.MaDiem);
        Assert.Equal(79.00m, banSau.DiemTong);

        var trangThai = await TaoDiemTongKetService(c, GiangVien1(c)).XemDiemHoiDongAsync(ban.MaDiem);
        Assert.True(trangThai.DaDu);
        Assert.Equal(70.00m, trangThai.TrungBinh100);
    }

    [Fact]
    public async Task SuaHoiDong_SvDaKhoaDiem_Tra409()
    {
        await using var c = await BoiCanh.TaoAsync();
        var gv3 = await ThemGiangVienThu3Async(c);
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);

        var banTracked = await c.Db.DiemTongKets.FirstAsync(x => x.Id == ban.MaDiem);
        banTracked.TrangThaiKhoa = TrangThaiKhoaDiem.DaKhoa;
        await c.Db.SaveChangesAsync();

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, tBM).SuaAsync(hd.MaHoiDong, new SuaHoiDongRequest
            {
                TenHoiDong = hd.TenHoiDong,
                MaCacGiangVien = new List<string> { c.GiangVien1.Id, c.GiangVien2.Id, gv3.Id }
            }));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task SuaHoiDong_GoGvDaNhap_Tra409()
    {
        await using var c = await BoiCanh.TaoAsync();
        var (_, hd, ban) = await ChuanBiHoiDongAsync(c, c.GiangVien1, c.GiangVien2);
        await TaoDiemTongKetService(c, GiangVien1(c)).NhapDiemHoiDongAsync(ban.MaDiem,
            new NhapDiemHoiDongRequest { Diem = 8m });

        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoHoiDongService(c, tBM).SuaAsync(hd.MaHoiDong, new SuaHoiDongRequest
            {
                TenHoiDong = hd.TenHoiDong,
                MaCacGiangVien = new List<string> { c.GiangVien2.Id }
            }));
        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task FeedbackDn_OK_Trung_422Va404_UyTinDung()
    {
        await using var c = await BoiCanh.TaoAsync();
        var fbSvc = new FeedbackDnService(c.Db, SinhVien1(c), c.Audit);

        // Chưa hoàn thành -> 422.
        var exChuaHt = await Assert.ThrowsAsync<AppException>(() =>
            fbSvc.TaoAsync(new Ojt.Application.Internship.Dtos.TaoFeedbackDnRequest
            {
                MaPhien = c.Phien1.Id,
                DiemHaiLong = 5
            }));
        Assert.Equal(422, exChuaHt.StatusCode);

        // Phiên của người khác -> 404.
        c.Phien1.TrangThai = TrangThaiPhienOjt.DaHoanThanh;
        await c.Db.SaveChangesAsync();
        var maNguoiDungSv2 = (await c.Db.SinhViens.AsNoTracking()
            .FirstAsync(s => s.Id == c.Phien2.MaSinhVien)).MaNguoiDung;
        var ex404 = await Assert.ThrowsAsync<AppException>(() =>
            new FeedbackDnService(c.Db, new FakeCurrentUser
            {
                MaNguoiDung = maNguoiDungSv2,
                VaiTro = VaiTro.SinhVien
            }, c.Audit).TaoAsync(new Ojt.Application.Internship.Dtos.TaoFeedbackDnRequest
            {
                MaPhien = c.Phien1.Id,
                DiemHaiLong = 5
            }));
        Assert.Equal(404, ex404.StatusCode);

        var fb1 = await fbSvc.TaoAsync(new Ojt.Application.Internship.Dtos.TaoFeedbackDnRequest
        {
            MaPhien = c.Phien1.Id,
            DiemHaiLong = 5,
            NhanXet = "Mentor tốt"
        });
        Assert.Equal(c.Phien1.MaDoanhNghiep, fb1.MaDoanhNghiep);

        var exTrung = await Assert.ThrowsAsync<AppException>(() =>
            fbSvc.TaoAsync(new Ojt.Application.Internship.Dtos.TaoFeedbackDnRequest
            {
                MaPhien = c.Phien1.Id,
                DiemHaiLong = 4
            }));
        Assert.Equal(409, exTrung.StatusCode);

        c.Phien2.TrangThai = TrangThaiPhienOjt.DaHoanThanh;
        await c.Db.SaveChangesAsync();
        // Phien2 thuộc DN2 — đổi về DN1 để cùng uy tín.
        c.Phien2.MaDoanhNghiep = c.Phien1.MaDoanhNghiep;
        await c.Db.SaveChangesAsync();
        await new FeedbackDnService(c.Db, new FakeCurrentUser
        {
            MaNguoiDung = maNguoiDungSv2,
            VaiTro = VaiTro.SinhVien
        }, c.Audit).TaoAsync(new Ojt.Application.Internship.Dtos.TaoFeedbackDnRequest
        {
            MaPhien = c.Phien2.Id,
            DiemHaiLong = 4
        });

        var dnSvc = new DoanhNghiepService(c.Db, QuanLy(), c.Audit, new FakeEmailSender(), new FakeThongBaoNotifier(), TestSupport.TaoConfig());
        var ds = await dnSvc.DanhSachAsync("Công ty A");
        var dn1 = Assert.Single(ds);
        Assert.Equal(4.50m, dn1.DiemUyTin);
        Assert.Equal(2, dn1.SoFeedback);
    }

    [Fact]
    public async Task XuatExcel_DungCotDong_QuyenVaNoiDung()
    {
        await using var c = await BoiCanh.TaoAsync();
        await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("Hội đồng", LoaiNguoiChamDiem.HoiDong, 40));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        var ex403 = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, SinhVien1(c)).XuatExcelAsync(BoiCanh.MaDot));
        Assert.Equal(403, ex403.StatusCode);

        var kq = await TaoDiemTongKetService(c, QuanLy()).XuatExcelAsync(BoiCanh.MaDot);
        Assert.Contains("spreadsheetml", kq.ContentType);
        Assert.True(kq.NoiDung.Length > 100);
        Assert.Equal((byte)'P', kq.NoiDung[0]);
        Assert.Equal((byte)'K', kq.NoiDung[1]);

        using var zip = new ZipArchive(new MemoryStream(kq.NoiDung), ZipArchiveMode.Read);
        var entry = zip.GetEntry("xl/worksheets/sheet1.xml");
        Assert.NotNull(entry);
        using var reader = new StreamReader(entry!.Open(), Encoding.UTF8);
        var xml = await reader.ReadToEndAsync();
        Assert.Contains("Hội đồng (40%)", xml);
        Assert.Contains("SV0001", xml);
        Assert.Contains("Chưa công bố", xml);
    }

    [Fact]
    public async Task XuatFile_MaTranQuyenVaCotThanhPhanCsv()
    {
        await using var c = await BoiCanh.TaoAsync();
        await ThemCauHinhThanhPhanAsync(c,
            ("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30),
            ("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 30),
            ("Hội đồng", LoaiNguoiChamDiem.HoiDong, 40));
        await TaoHaiPhieuChamAsync(c, 80m, 90m);
        await TaoDiemTongKetService(c, GiangVien1(c))
            .ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        // TrungKhoa xuất Excel được (DuocXemToanBo gồm kiêm nhiệm qua CacVaiTro).
        var trungKhoa = new FakeCurrentUser { VaiTro = VaiTro.TrungKhoa };
        var excel = await TaoDiemTongKetService(c, trungKhoa).XuatExcelAsync(BoiCanh.MaDot);
        Assert.Contains("spreadsheetml", excel.ContentType);
        Assert.True(excel.NoiDung.Length > 100);

        // TrungBoMon xuất CSV được, có cột thành phần động "Hội đồng (40%)".
        var tBM = new FakeCurrentUser { VaiTro = VaiTro.TrungBoMon };
        var csv = await TaoDiemTongKetService(c, tBM).XuatCsvAsync(BoiCanh.MaDot);
        var noiDungCsv = Encoding.UTF8.GetString(csv.NoiDung)
            .TrimStart('\uFEFF');
        Assert.Contains("Hội đồng (40%)", noiDungCsv);
        Assert.Contains("SV0001", noiDungCsv);

        // Sinh viên bị chặn cả hai đường xuất.
        var exExcelSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, SinhVien1(c)).XuatExcelAsync(BoiCanh.MaDot));
        Assert.Equal(403, exExcelSv.StatusCode);

        var exCsvSv = await Assert.ThrowsAsync<AppException>(() =>
            TaoDiemTongKetService(c, SinhVien1(c)).XuatCsvAsync(BoiCanh.MaDot));
        Assert.Equal(403, exCsvSv.StatusCode);
    }

    [Fact]
    public async Task ThongKe_DemDungTieuChi()
    {
        await using var c = await BoiCanh.TaoAsync();

        async Task ThemBanAsync(SinhVien sv, string? xepLoai, decimal? diemTong, string khoa)
        {
            c.Db.DiemTongKets.Add(new DiemTongKet
            {
                MaDot = BoiCanh.MaDot,
                MaSinhVien = sv.Id,
                DiemTong = diemTong,
                DiemTongDieuChinh = diemTong,
                XepLoai = xepLoai,
                TrangThaiKhoa = khoa
            });
            await c.Db.SaveChangesAsync();
        }

        await ThemBanAsync(c.SinhVien1, XepLoai.A, 90m, TrangThaiKhoaDiem.DaKhoa);
        var sv2ThongKe = await c.Db.SinhViens.FirstAsync(s => s.Id == c.Phien2.MaSinhVien);
        await ThemBanAsync(sv2ThongKe, XepLoai.B, 70m, TrangThaiKhoaDiem.DaKhoa);

        var sv3User = new NguoiDung
        {
            HoTen = "SV Ba",
            Email = "sv0003@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            PhaiDoiMatKhau = false
        };
        c.Db.NguoiDungs.Add(sv3User);
        await c.Db.SaveChangesAsync();
        var sv3 = new SinhVien { MaNguoiDung = sv3User.Id, MaSoSinhVien = "SV0003" };
        c.Db.SinhViens.Add(sv3);
        await c.Db.SaveChangesAsync();
        await ThemBanAsync(sv3, XepLoai.I, null, TrangThaiKhoaDiem.DaKhoa);

        var sv4User = new NguoiDung
        {
            HoTen = "SV Bốn",
            Email = "sv0004@sv.ute.udn.vn",
            VaiTro = VaiTro.SinhVien,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            PhaiDoiMatKhau = false
        };
        c.Db.NguoiDungs.Add(sv4User);
        await c.Db.SaveChangesAsync();
        var sv4 = new SinhVien { MaNguoiDung = sv4User.Id, MaSoSinhVien = "SV0004" };
        c.Db.SinhViens.Add(sv4);
        await c.Db.SaveChangesAsync();
        await ThemBanAsync(sv4, null, null, TrangThaiKhoaDiem.ChuaKhoa);

        var tk = await TaoDiemTongKetService(c, QuanLy()).ThongKeAsync(BoiCanh.MaDot);

        Assert.Equal(4, tk.TongSoBanGhi);
        Assert.Equal(3, tk.DaKhoa);
        Assert.Equal(1, tk.ChuaKhoa);
        Assert.Equal(2, tk.ChuaDuDiem);
        Assert.Equal(80.00m, tk.DiemTrungBinhCuaDaKhoa);
        Assert.Equal(70.00m, tk.DiemThapNhat);
        Assert.Equal(90.00m, tk.DiemCaoNhat);
        Assert.Equal(1, tk.PhanBoXepLoai[XepLoai.A]);
        Assert.Equal(1, tk.PhanBoXepLoai[XepLoai.B]);
        Assert.Equal(1, tk.PhanBoXepLoai[XepLoai.I]);
        Assert.Equal(0, tk.PhanBoXepLoai[XepLoai.C]);
    }
}
