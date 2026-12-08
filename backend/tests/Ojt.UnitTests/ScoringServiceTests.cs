using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Application.Scoring.Validators;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Scoring;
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

        var xacNhan = await TaoDanhGiaThucTapService(c, QuanLy())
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

        await TaoDanhGiaThucTapService(c, QuanLy()).XoaAsync(cham.MaDanhGia);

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

        var khoa = await TaoDiemTongKetService(c, QuanLy())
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
    public async Task DiemTongKet_DaKhoa_KhongChotLai()
    {
        await using var c = await BoiCanh.TaoAsync();
        await TaoHaiPhieuChamAsync(c, 80m, 90m);

        var service = TaoDiemTongKetService(c, GiangVien1(c));
        var ban = await service.ChotAsync(new ChotDiemRequest { MaPhien = c.Phien1.Id });

        await TaoDiemTongKetService(c, QuanLy()).KhoaAsync(ban.MaDiem, new KhoaDiemRequest());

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

        var quanLy = TaoDiemTongKetService(c, QuanLy());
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
                NgayBatDauThucTap = new DateOnly(2026, 2, 1),
                NgayKetThucThucTap = new DateOnly(2026, 5, 15),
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
}
