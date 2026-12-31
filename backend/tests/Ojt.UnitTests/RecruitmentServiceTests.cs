using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Application.Recruitment.Validators;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Data;
using Ojt.Infrastructure.Recruitment;
using Xunit;

namespace Ojt.UnitTests;

/// <summary>Kiểm thử nghiệp vụ P2: đợt thực tập, bài tuyển dụng, ứng tuyển và trừ slot.</summary>
public class RecruitmentServiceTests
{
    // -------------------------------------------------------------------
    // Bộ dữ liệu dùng chung
    // -------------------------------------------------------------------
    private const string MaDoanhNghiep = "dddddddd-0000-0000-0000-000000000001";
    private const string MaDoanhNghiepKhac = "dddddddd-0000-0000-0000-000000000002";

    private sealed class BoiCanh
    {
        public required AppDbContext Db { get; init; }
        public required DotOjt Dot { get; init; }
        public required SinhVien SinhVien { get; init; }
        public required NguoiDung NguoiDungDn { get; init; }
        public required NhanVienDn NhanVienDn { get; init; }
        public string MaHocPhanQldt { get; init; } = string.Empty;
        public string MaDot => Dot.Id;
    }

    private static async Task<BoiCanh> ChuanBiAsync(string trangThaiDot = TrangThaiDotOjt.DangDienRa)
    {
        var db = TestSupport.TaoDb();

        var dot = new DotOjt
        {
            TenDot = "Đợt test",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrangThai = trangThaiDot
        };
        db.DotOjts.Add(dot);

        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDoanhNghiep,
            TenDoanhNghiep = "Công ty Test",
            MaSoThue = "1234567890",
            TrangThai = "HoatDong"
        });

        db.DoanhNghieps.Add(new DoanhNghiep
        {
            Id = MaDoanhNghiepKhac,
            TenDoanhNghiep = "Công ty Khác",
            MaSoThue = "1234567891",
            TrangThai = "HoatDong"
        });

        var nguoiDungDn = new NguoiDung
        {
            HoTen = "Nhân viên DN",
            Email = "mentor01@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        db.NguoiDungs.Add(nguoiDungDn);

        var nhanVienDn = new NhanVienDn
        {
            MaDoanhNghiep = MaDoanhNghiep,
            MaNguoiDung = nguoiDungDn.Id
        };
        db.NhanVienDns.Add(nhanVienDn);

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

        db.DanhMucKyNangs.Add(new DanhMucKyNang
        {
            Id = "90000000-0000-0000-0000-000000000001",
            TenKyNang = "C# / .NET"
        });

        // Học phần đã đồng bộ QLDT (mã 5505333) — bắt buộc để tạo đợt mới.
        var hocPhanQldt = new HocPhan
        {
            TenHocPhan = "Học kỳ doanh nghiệp CNTT",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            MaQldt = "5505333",
            KhoaApDung = "CNS",
            SoTinChi = 3
        };
        db.HocPhans.Add(hocPhanQldt);

        await db.SaveChangesAsync();

        return new BoiCanh
        {
            Db = db,
            Dot = dot,
            SinhVien = sinhVien,
            NguoiDungDn = nguoiDungDn,
            NhanVienDn = nhanVienDn,
            MaHocPhanQldt = hocPhanQldt.Id
        };
    }

    private static FakeCurrentUser NguoiDungDn(BoiCanh c) => new()
    {
        MaNguoiDung = c.NguoiDungDn.Id,
        VaiTro = VaiTro.NhanVienDN
    };

    private static FakeCurrentUser GiaoVu() => new() { VaiTro = VaiTro.GiaoVu };

    private static FakeCurrentUser TruongBoMon() => new() { VaiTro = VaiTro.TrungBoMon };

    /// <summary>Giáo vụ kiêm nhiệm Trưởng bộ môn (vai trò phụ qua CacVaiTro).</summary>
    private static FakeCurrentUser GiaoVuKiemTruongBoMon() => new()
    {
        VaiTro = VaiTro.GiaoVu,
        VaiTroPhu = VaiTro.TrungBoMon
    };

    private static FakeCurrentUser SinhVienCua(BoiCanh c) => new()
    {
        MaNguoiDung = c.SinhVien.MaNguoiDung,
        VaiTro = VaiTro.SinhVien
    };

    private static DotOjtService TaoDotService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger());

    private static BaiTuyenDungService TaoBaiService(BoiCanh c, ICurrentUser nguoiDung)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), new FakeThongBaoNotifier());

    private static UngTuyenService TaoUngTuyenService(BoiCanh c, ICurrentUser nguoiDung, FakeEmailSender? email = null)
        => new(c.Db, nguoiDung, new FakeAuditLogger(), email ?? new FakeEmailSender(), new FakeThongBaoNotifier());

    private static TaoBaiTuyenDungRequest BaiRequest(BoiCanh c, int soLuong = 2) => new()
    {
        MaDot = c.MaDot,
        TenViTri = "Thực tập Backend .NET",
        SoLuong = soLuong,
        MoTaCongViec = "Làm API với ASP.NET Core",
        YeuCauKyNangs = new List<YeuCauKyNangRequest>
        {
            new() { MaDanhMucKyNang = "90000000-0000-0000-0000-000000000001", MucDoToiThieu = 3, BatBuoc = true }
        }
    };

    /// <summary>Tạo bài đã duyệt để test luồng ứng tuyển.</summary>
    private static async Task<BaiTuyenDung> TaoBaiDaDuyetAsync(BoiCanh c, int soLuong = 2, int conLai = 2)
    {
        var bai = new BaiTuyenDung
        {
            MaDot = c.MaDot,
            MaDoanhNghiep = MaDoanhNghiep,
            TenViTri = "Thực tập Backend .NET",
            SoLuong = soLuong,
            SoLuongConLai = conLai,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        };

        c.Db.BaiTuyenDungs.Add(bai);
        await c.Db.SaveChangesAsync();
        return bai;
    }

    private static async Task<HoSoUngTuyen> TaoHoSoAsync(BoiCanh c, BaiTuyenDung bai, string trangThai)
    {
        var hoSo = new HoSoUngTuyen
        {
            MaSinhVien = c.SinhVien.Id,
            MaBai = bai.Id,
            TrangThai = trangThai,
            NgayNop = DateTime.UtcNow
        };

        c.Db.HoSoUngTuyens.Add(hoSo);
        await c.Db.SaveChangesAsync();
        return hoSo;
    }

    private static async Task<HoSoCaNhan> TaoCvAsync(BoiCanh c, string tieuDe = "CV Backend .NET")
    {
        var cv = new HoSoCaNhan
        {
            MaSinhVien = c.SinhVien.Id,
            TieuDe = tieuDe,
            ViTriMongMuon = "Backend Intern",
            ThuGioiThieu = "Em yêu thích lập trình .NET.",
            KyNangJson = "[]",
            KinhNghiemJson = "[]",
            ChungChiJson = "[]"
        };

        c.Db.HoSoCaNhans.Add(cv);
        await c.Db.SaveChangesAsync();
        return cv;
    }

    // -------------------------------------------------------------------
    // P2.1 — đợt thực tập
    // -------------------------------------------------------------------
    [Fact]
    public async Task TaoDot_TrungHocKyNamHocTenDot_KhongChoPhep()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt test",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31)
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task TaoDot_CungHocKyNamHoc_KhacTenDot_ChoPhep()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var kq = await service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Thực tập chuyên môn HK1 2026-2027",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31)
        });

        Assert.Equal("Thực tập chuyên môn HK1 2026-2027", kq.TenDot);
        Assert.Equal("HK1", kq.HocKy);
        Assert.Equal("2026-2027", kq.NamHoc);
    }

    [Fact]
    public async Task TaoDot_HopLe_TaoOMauChuanBi()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var kq = await service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt HK2",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5),
            NgayKetThuc = new DateOnly(2027, 5, 30),
            TrongSoDiemDoanhNghiep = 30,
            TrongSoGiangVien = 70
        });

        Assert.Equal(TrangThaiDotOjt.ChuanBi, kq.TrangThai);
        Assert.Equal(30, kq.TrongSoDiemDoanhNghiep);
        Assert.Equal(70, kq.TrongSoGiangVien);
    }

    [Fact]
    public async Task TaoDot_KhongNhapHanUngTuyen_MacDinhMotThangVaChotDanhSach()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var kq = await service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt HK2",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5),
            NgayKetThuc = new DateOnly(2027, 5, 30),
            TrongSoDiemDoanhNghiep = 30,
            TrongSoGiangVien = 70
        });

        Assert.Equal(new DateOnly(2027, 2, 5), kq.HanUngTuyen);
        Assert.Equal(new DateOnly(2027, 2, 5), kq.NgayChotDanhSach);

        // Hạn nộp điểm cuối cùng tự tính: ngày kết thúc (30/05/2027) + 1 tháng, cuối ngày giờ VN → 16:59:59 UTC.
        Assert.Equal(new DateTime(2027, 6, 30, 16, 59, 59, DateTimeKind.Utc), kq.HanNopDiem);
    }

    [Fact]
    public async Task TaoDot_ThieuTenVaNgayKetThuc_TuSinhTenTuHocPhanVaMacDinh5Thang()
    {
        var c = await ChuanBiAsync();
        var hocPhan = new HocPhan
        {
            TenHocPhan = "Học kỳ doanh nghiệp",
            LoaiMon = LoaiHocPhan.HocKyDoanhNghiep,
            KhoaApDung = "CNTT",
            MaQldt = "5505333",
            SoTinChi = 3
        };
        c.Db.HocPhans.Add(hocPhan);
        await c.Db.SaveChangesAsync();

        var kq = await TaoDotService(c, TruongBoMon()).TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "",
            MaHocPhan = hocPhan.Id,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5)
            // NgayKetThuc để trống → mặc định +5 tháng
        });

        Assert.Equal("Học kỳ doanh nghiệp CNTT HK2 2026-2027", kq.TenDot);
        Assert.Equal(new DateOnly(2027, 6, 5), kq.NgayKetThuc);

        // Bắt đầu 05/01/2027 + 5 tháng học = kết thúc 05/06/2027; +1 tháng nữa = hạn nộp điểm 05/07/2027 cuối ngày VN.
        Assert.Equal(new DateTime(2027, 7, 5, 16, 59, 59, DateTimeKind.Utc), kq.HanNopDiem);

        // Không kèm danh sách thành phần → tự sinh mặc định DN 30 + GVHD 70.
        var thanhPhan = await TaoDotService(c, TruongBoMon()).DanhSachThanhPhanDiemAsync(kq.MaDot);
        Assert.Equal(2, thanhPhan.Count);
        Assert.Equal(100, thanhPhan.Sum(t => t.TrongSo));
    }

    [Fact]
    public async Task TaoDot_ThanhPhanTongKhac100_Tra422_Tong100_LuuDuoc()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt lỗi trọng số",
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5),
            NgayKetThuc = new DateOnly(2027, 5, 30),
            ThanhPhanDiem = new List<ThanhPhanDiemItemRequest>
            {
                new() { TenThanhPhan = "Doanh nghiệp chấm", LoaiNguoiCham = LoaiNguoiChamDiem.DoanhNghiep, TrongSo = 40 },
                new() { TenThanhPhan = "Giảng viên hướng dẫn", LoaiNguoiCham = LoaiNguoiChamDiem.GiangVienHD, TrongSo = 40 }
            }
        }));
        Assert.Equal(422, ex.StatusCode);

        var kq = await service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt trọng số đúng",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5),
            NgayKetThuc = new DateOnly(2027, 5, 30),
            ThanhPhanDiem = new List<ThanhPhanDiemItemRequest>
            {
                new() { TenThanhPhan = "Doanh nghiệp chấm", LoaiNguoiCham = LoaiNguoiChamDiem.DoanhNghiep, TrongSo = 30 },
                new() { TenThanhPhan = "Hội đồng", LoaiNguoiCham = LoaiNguoiChamDiem.HoiDong, TrongSo = 20 },
                new() { TenThanhPhan = "Giảng viên hướng dẫn", LoaiNguoiCham = LoaiNguoiChamDiem.GiangVienHD, TrongSo = 50 }
            }
        });

        var thanhPhan = await service.DanhSachThanhPhanDiemAsync(kq.MaDot);
        Assert.Equal(3, thanhPhan.Count);
        Assert.Equal(100, thanhPhan.Sum(t => t.TrongSo));
    }

    [Fact]
    public async Task LuuThanhPhanDiem_TrungTen_Tra422_DaCoDiem_Tra409()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        var exTrungTen = await Assert.ThrowsAsync<AppException>(() => service.LuuThanhPhanDiemAsync(c.MaDot,
            new LuuThanhPhanDiemRequest
            {
                ThanhPhanDiem = new List<ThanhPhanDiemItemRequest>
                {
                    new() { TenThanhPhan = "Phần A", LoaiNguoiCham = LoaiNguoiChamDiem.DoanhNghiep, TrongSo = 50 },
                    new() { TenThanhPhan = "phần a", LoaiNguoiCham = LoaiNguoiChamDiem.GiangVienHD, TrongSo = 50 }
                }
            }));
        Assert.Equal(422, exTrungTen.StatusCode);

        // Đợt đã có điểm đầu tiên (phiếu DN của một phiên trong đợt) → khóa sửa trọng số.
        var phien = new PhienOjt
        {
            MaDot = c.MaDot,
            MaSinhVien = c.SinhVien.Id,
            MaDoanhNghiep = MaDoanhNghiep,
            TrangThai = TrangThaiPhienOjt.DangThucTap
        };
        c.Db.PhienOjts.Add(phien);
        c.Db.DanhGiaThucTaps.Add(new DanhGiaThucTap { MaPhien = phien.Id });
        await c.Db.SaveChangesAsync();

        var exDaCoDiem = await Assert.ThrowsAsync<AppException>(() => service.LuuThanhPhanDiemAsync(c.MaDot,
            new LuuThanhPhanDiemRequest
            {
                ThanhPhanDiem = new List<ThanhPhanDiemItemRequest>
                {
                    new() { TenThanhPhan = "Doanh nghiệp chấm", LoaiNguoiCham = LoaiNguoiChamDiem.DoanhNghiep, TrongSo = 30 },
                    new() { TenThanhPhan = "Giảng viên hướng dẫn", LoaiNguoiCham = LoaiNguoiChamDiem.GiangVienHD, TrongSo = 70 }
                }
            }));
        Assert.Equal(409, exDaCoDiem.StatusCode);
    }

    [Fact]
    public async Task SuaDot_DaKhoa_KhongChoSua()
    {
        var c = await ChuanBiAsync(TrangThaiDotOjt.DaKhoa);
        var service = TaoDotService(c, TruongBoMon());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.SuaAsync(c.MaDot, new SuaDotOjtRequest
        {
            TenDot = "Đổi tên",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31)
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task XoaDot_DangCoBaiTuyenDung_KhongChoXoa()
    {
        var c = await ChuanBiAsync(TrangThaiDotOjt.ChuanBi);
        await TaoBaiDaDuyetAsync(c);

        var service = TaoDotService(c, TruongBoMon());
        var ex = await Assert.ThrowsAsync<AppException>(() => service.XoaAsync(c.MaDot));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public void Validator_Dot_TrongSoKhongBang100_KhongHopLe()
    {
        var validator = new TaoDotOjtRequestValidator();

        var ketQua = validator.Validate(new TaoDotOjtRequest
        {
            TenDot = "Đợt lỗi",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            TrongSoDiemDoanhNghiep = 40,
            TrongSoGiangVien = 40
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "trongSoDiemDoanhNghiep");
    }

    [Fact]
    public void Validator_Dot_NgayKetThucTruocNgayBatDau_KhongHopLe()
    {
        var validator = new TaoDotOjtRequestValidator();

        var ketQua = validator.Validate(new TaoDotOjtRequest
        {
            TenDot = "Đợt lỗi",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 8, 1)
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "ngayKetThuc");
    }

    [Fact]
    public void Validator_Dot_HanUngTuyenQuaMotThang_KhongHopLe()
    {
        var validator = new TaoDotOjtRequestValidator();

        var ketQua = validator.Validate(new TaoDotOjtRequest
        {
            TenDot = "Đợt lỗi",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            HanUngTuyen = new DateOnly(2026, 10, 2)
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "hanUngTuyen");
    }

    [Fact]
    public void Validator_Dot_NgayChotDanhSachTruocHanUngTuyen_KhongHopLe()
    {
        var validator = new TaoDotOjtRequestValidator();

        var ketQua = validator.Validate(new TaoDotOjtRequest
        {
            TenDot = "Đợt lỗi",
            HocKy = "HK1",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2026, 9, 1),
            NgayKetThuc = new DateOnly(2026, 12, 31),
            HanUngTuyen = new DateOnly(2026, 9, 20),
            NgayChotDanhSach = new DateOnly(2026, 9, 10)
        });

        Assert.False(ketQua.IsValid);
        Assert.Contains(ketQua.Errors, e => e.PropertyName == "ngayChotDanhSach");
    }

    // -------------------------------------------------------------------
    // P2.2 / P2.3 — bài tuyển dụng
    // -------------------------------------------------------------------
    [Fact]
    public async Task TaoBai_TaiKhoanChuaGanDoanhNghiep_BiChan()
    {
        var c = await ChuanBiAsync();
        var nguoiDung = new FakeCurrentUser { VaiTro = VaiTro.NhanVienDN };
        var service = TaoBaiService(c, nguoiDung);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(BaiRequest(c)));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task TaoBai_DotDaKetThuc_KhongChoDang()
    {
        var c = await ChuanBiAsync(TrangThaiDotOjt.DaKetThuc);
        var service = TaoBaiService(c, NguoiDungDn(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(BaiRequest(c)));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task TaoBai_HopLe_ChoDuyet_VaConDuSlot()
    {
        var c = await ChuanBiAsync();
        var service = TaoBaiService(c, NguoiDungDn(c));

        var kq = await service.TaoAsync(BaiRequest(c, soLuong: 3));

        Assert.Equal(TrangThaiDuyetBaiTuyenDung.ChoDuyet, kq.TrangThaiDuyet);
        Assert.Equal(3, kq.SoLuong);
        Assert.Equal(3, kq.SoLuongConLai);
        Assert.Single(kq.YeuCauKyNangs);
        Assert.Equal("C# / .NET", kq.YeuCauKyNangs[0].TenKyNang);
    }

    [Fact]
    public async Task TaoBai_NganhKhongTonTai_422()
    {
        var c = await ChuanBiAsync();
        var service = TaoBaiService(c, NguoiDungDn(c));
        var request = BaiRequest(c);
        request.MaNganh = Guid.NewGuid().ToString();

        var ex = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(request));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task TaoBai_GanNganh_LocTheoNganh()
    {
        var c = await ChuanBiAsync();
        var nganh = new Nganh { TenNganh = "Công nghệ số", TenKhoa = "Khoa Công nghệ số", ThuTu = 8 };
        c.Db.Nganhs.Add(nganh);
        await c.Db.SaveChangesAsync();

        var service = TaoBaiService(c, NguoiDungDn(c));
        var request = BaiRequest(c);
        request.MaNganh = nganh.Id;
        var kq = await service.TaoAsync(request);

        Assert.Equal(nganh.Id, kq.MaNganh);
        Assert.Equal("Công nghệ số", kq.TenNganh);

        var loc = await service.DanhSachAsync(new BaiTuyenDungQuery { MaNganh = nganh.Id });
        Assert.Equal(1, loc.TotalItems);
    }

    [Fact]
    public async Task DuyetBai_LanHai_BaoXungDot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var service = TaoBaiService(c, TruongBoMon());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.DuyetAsync(bai.Id));

        Assert.Equal(409, ex.StatusCode);
    }

    /// <summary>Bài chờ duyệt để test ma trận quyền duyệt/trả (Đợt 0).</summary>
    private static async Task<BaiTuyenDung> TaoBaiChoDuyetAsync(BoiCanh c)
    {
        var bai = new BaiTuyenDung
        {
            MaDot = c.MaDot,
            MaDoanhNghiep = MaDoanhNghiep,
            TenViTri = "Thực tập Backend .NET",
            SoLuong = 2,
            SoLuongConLai = 2,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        };

        c.Db.BaiTuyenDungs.Add(bai);
        await c.Db.SaveChangesAsync();
        return bai;
    }

    [Fact]
    public async Task DuyetBai_TrungBoMon_DuyetDuoc()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiChoDuyetAsync(c);

        var kq = await TaoBaiService(c, TruongBoMon()).DuyetAsync(bai.Id);

        Assert.Equal(TrangThaiDuyetBaiTuyenDung.DaDuyet, kq.TrangThaiDuyet);
    }

    [Fact]
    public async Task DuyetBai_GiaoVu_BiCam403()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiChoDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() => TaoBaiService(c, GiaoVu()).DuyetAsync(bai.Id));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task DuyetBai_GiaoVuKiemNhiemTrungBoMon_DuyetDuoc()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiChoDuyetAsync(c);

        var kq = await TaoBaiService(c, GiaoVuKiemTruongBoMon()).DuyetAsync(bai.Id);

        Assert.Equal(TrangThaiDuyetBaiTuyenDung.DaDuyet, kq.TrangThaiDuyet);
    }

    [Fact]
    public async Task TraVeBai_GiaoVu_BiCam403()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiChoDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoBaiService(c, GiaoVu()).TraVeAsync(bai.Id, new TraVeBaiTuyenDungRequest { LyDo = "Thiếu mô tả" }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task TaoDot_KhongChonHocPhanHoacHocPhanChuaCoMaQldt_Tra422()
    {
        var c = await ChuanBiAsync();
        var service = TaoDotService(c, TruongBoMon());

        // Không chọn học phần liên kết → 422 (chỉ tạo đợt từ học phần QLDT).
        var loi1 = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt không học phần",
            HocKy = "HK3",
            NamHoc = "2027-2028",
            NgayBatDau = new DateOnly(2027, 9, 1)
        }));
        Assert.Equal(422, loi1.StatusCode);

        // Học phần chưa có mã QLDT → 422.
        var hocPhanChuaQldt = new HocPhan { TenHocPhan = "Môn tự tạo", LoaiMon = LoaiHocPhan.HocKyDoanhNghiep };
        c.Db.HocPhans.Add(hocPhanChuaQldt);
        await c.Db.SaveChangesAsync();

        var loi2 = await Assert.ThrowsAsync<AppException>(() => service.TaoAsync(new TaoDotOjtRequest
        {
            TenDot = "Đợt học phần thường",
            MaHocPhan = hocPhanChuaQldt.Id,
            HocKy = "HK3",
            NamHoc = "2027-2028",
            NgayBatDau = new DateOnly(2027, 9, 1)
        }));
        Assert.Equal(422, loi2.StatusCode);
    }

    [Fact]
    public async Task TaoDot_GiaoVu_BiCam403_TrungBoMonVaKiemNhiemTaoDuoc()
    {
        var c = await ChuanBiAsync();
        var request = new TaoDotOjtRequest
        {
            TenDot = "Đợt HK2",
            MaHocPhan = c.MaHocPhanQldt,
            HocKy = "HK2",
            NamHoc = "2026-2027",
            NgayBatDau = new DateOnly(2027, 1, 5),
            NgayKetThuc = new DateOnly(2027, 5, 30),
            TrongSoDiemDoanhNghiep = 30,
            TrongSoGiangVien = 70
        };

        var ex = await Assert.ThrowsAsync<AppException>(() => TaoDotService(c, GiaoVu()).TaoAsync(request));
        Assert.Equal(403, ex.StatusCode);

        var kq = await TaoDotService(c, GiaoVuKiemTruongBoMon()).TaoAsync(request);
        Assert.Equal(TrangThaiDotOjt.ChuanBi, kq.TrangThai);
    }

    [Fact]
    public async Task ChiTietBai_SinhVienXemBaiChuaDuyet_Tra404()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiChoDuyetAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            TaoBaiService(c, SinhVienCua(c)).ChiTietAsync(bai.Id));

        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task DongBai_GiaoVu_DongDuocBaiDaDuyet()
    {
        var c = await ChuanBiAsync();
        // Còn 2 chỉ tiêu nhưng giáo vụ vẫn đóng được (bài spam/sai nội dung).
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 2);
        var service = TaoBaiService(c, GiaoVu());

        var kq = await service.DongAsync(bai.Id);

        Assert.Equal(TrangThaiTuyen.DaDong, kq.TrangThaiTuyen);
    }

    [Fact]
    public async Task DongBai_DoanhNghiepConChiTieu_BaoXungDot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 1);
        var service = TaoBaiService(c, NguoiDungDn(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.DongAsync(bai.Id));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DongBai_DoanhNghiepDuChiTieu_DongDuoc()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 0);
        var service = TaoBaiService(c, NguoiDungDn(c));

        var kq = await service.DongAsync(bai.Id);

        Assert.Equal(TrangThaiTuyen.DaDong, kq.TrangThaiTuyen);
    }

    [Fact]
    public async Task DongBai_BaiChuaDuyet_BaoXungDot()
    {
        var c = await ChuanBiAsync();
        var bai = new BaiTuyenDung
        {
            MaDot = c.MaDot,
            MaDoanhNghiep = MaDoanhNghiep,
            TenViTri = "Bài chưa duyệt",
            SoLuong = 1,
            SoLuongConLai = 1,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        };
        c.Db.BaiTuyenDungs.Add(bai);
        await c.Db.SaveChangesAsync();

        var service = TaoBaiService(c, GiaoVu());
        var ex = await Assert.ThrowsAsync<AppException>(() => service.DongAsync(bai.Id));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task DanhSachBai_SinhVienChiThayBaiDaDuyet()
    {
        var c = await ChuanBiAsync();
        await TaoBaiDaDuyetAsync(c);

        c.Db.BaiTuyenDungs.Add(new BaiTuyenDung
        {
            MaDot = c.MaDot,
            MaDoanhNghiep = MaDoanhNghiep,
            TenViTri = "Bài chưa duyệt",
            SoLuong = 1,
            SoLuongConLai = 1,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen
        });
        await c.Db.SaveChangesAsync();

        var service = TaoBaiService(c, SinhVienCua(c));
        var kq = await service.DanhSachAsync(new BaiTuyenDungQuery());

        Assert.Single(kq.Items);
        Assert.Equal(TrangThaiDuyetBaiTuyenDung.DaDuyet, kq.Items[0].TrangThaiDuyet);
    }

    [Fact]
    public async Task ChiTietBai_DoanhNghiepKhac_TraVe404()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);

        // Nhân viên của DN khác
        var nguoiDung = new NguoiDung
        {
            HoTen = "Nhân viên DN khác",
            Email = "mentor02@gmail.com",
            VaiTro = VaiTro.NhanVienDN,
            TrangThai = TrangThaiNguoiDung.HoatDong
        };
        c.Db.NguoiDungs.Add(nguoiDung);
        c.Db.NhanVienDns.Add(new NhanVienDn { MaDoanhNghiep = MaDoanhNghiepKhac, MaNguoiDung = nguoiDung.Id });
        await c.Db.SaveChangesAsync();

        var service = TaoBaiService(c, new FakeCurrentUser { MaNguoiDung = nguoiDung.Id, VaiTro = VaiTro.NhanVienDN });
        var ex = await Assert.ThrowsAsync<AppException>(() => service.ChiTietAsync(bai.Id));

        Assert.Equal(404, ex.StatusCode);
    }

    // -------------------------------------------------------------------
    // P2.4 – P2.6 — ứng tuyển, phỏng vấn, trừ slot
    // -------------------------------------------------------------------
    [Fact]
    public async Task NopHoSo_BaiChuaDuyet_BiChan()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        bai.TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet;
        await c.Db.SaveChangesAsync();

        var service = TaoUngTuyenService(c, SinhVienCua(c));
        var cv = await TaoCvAsync(c);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task NopHoSo_ThieuHoSoCaNhan_Tra422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var service = TaoUngTuyenService(c, SinhVienCua(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = "khong-ton-tai"
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task NopHoSo_ChonCv_LuuDungHoSo()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);
        var service = TaoUngTuyenService(c, SinhVienCua(c));

        var kq = await service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        });

        Assert.Equal(cv.Id, kq.MaHoSoCaNhan);
        Assert.Equal("CV Backend .NET", kq.TieuDeHoSo);
        Assert.Equal("Backend Intern", kq.ViTriMongMuon);
    }

    [Fact]
    public async Task NopHoSo_LanHaiCungBai_BaoXungDot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);
        var service = TaoUngTuyenService(c, SinhVienCua(c));

        await service.NopHoSoAsync(new NopHoSoRequest { MaBai = bai.Id, MaHoSoCaNhan = cv.Id });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task NopHoSo_CvCuaSinhVienKhac_Tra422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);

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

        var service = TaoUngTuyenService(c, new FakeCurrentUser
        {
            MaNguoiDung = nguoiDungKhac.Id,
            VaiTro = VaiTro.SinhVien
        });

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task NopHoSo_QuaHanUngTuyenCuaDot_BiChan()
    {
        var c = await ChuanBiAsync();
        c.Dot.HanUngTuyen = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        await c.Db.SaveChangesAsync();

        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);
        var service = TaoUngTuyenService(c, SinhVienCua(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(409, ex.StatusCode);
        Assert.Contains("quá hạn ứng tuyển của đợt", ex.Message);
    }

    [Fact]
    public async Task NopHoSo_DungNgayChotDanhSachKhiDotChuaCoHanUngTuyen_BiChan()
    {
        var c = await ChuanBiAsync();
        c.Dot.NgayChotDanhSach = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1);
        await c.Db.SaveChangesAsync();

        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);
        var service = TaoUngTuyenService(c, SinhVienCua(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.NopHoSoAsync(new NopHoSoRequest
        {
            MaBai = bai.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task ThemSinhVien_GiangVien_TaoHoSoTiepNhan_KhongTruSlot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 1, conLai: 0);
        var cv = await TaoCvAsync(c);

        var service = TaoUngTuyenService(c, new FakeCurrentUser { VaiTro = VaiTro.GiangVien });

        var kq = await service.ThemSinhVienAsync(new ThemSinhVienVaoBaiRequest
        {
            MaBai = bai.Id,
            MaSinhVien = c.SinhVien.Id,
            MaHoSoCaNhan = cv.Id
        });

        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, kq.TrangThai);
        Assert.Equal(cv.Id, kq.MaHoSoCaNhan);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(0, baiSau.SoLuongConLai);
    }

    [Fact]
    public async Task ThemSinhVien_BoSungSlotKhiConCho()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 2);
        var cv = await TaoCvAsync(c);

        var service = TaoUngTuyenService(c, new FakeCurrentUser { VaiTro = VaiTro.GiaoVu });

        await service.ThemSinhVienAsync(new ThemSinhVienVaoBaiRequest
        {
            MaBai = bai.Id,
            MaSinhVien = c.SinhVien.Id,
            MaHoSoCaNhan = cv.Id
        });

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(1, baiSau.SoLuongConLai);
    }

    [Fact]
    public async Task ThemSinhVien_SinhVienBiChan403()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var cv = await TaoCvAsync(c);

        var service = TaoUngTuyenService(c, SinhVienCua(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.ThemSinhVienAsync(new ThemSinhVienVaoBaiRequest
        {
            MaBai = bai.Id,
            MaSinhVien = c.SinhVien.Id,
            MaHoSoCaNhan = cv.Id
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task MoiPhongVan_TrucTiep_BiChan422()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var ex = await Assert.ThrowsAsync<AppException>(() => service.MoiPhongVanAsync(hoSo.Id, new MoiPhongVanRequest
        {
            NgayPhongVan = DateTime.UtcNow.AddDays(3),
            HinhThuc = HinhThucPhongVan.TrucTiep
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task MoiPhongVan_Online_ChuyenSangMoiPv_VaGuiMail()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var email = new FakeEmailSender();
        var service = TaoUngTuyenService(c, NguoiDungDn(c), email);

        var kq = await service.MoiPhongVanAsync(hoSo.Id, new MoiPhongVanRequest
        {
            NgayPhongVan = DateTime.UtcNow.AddDays(3),
            HinhThuc = HinhThucPhongVan.Online
        });

        Assert.Equal(TrangThaiHoSoUngTuyen.MoiPV, kq.TrangThai);
        Assert.Equal(HinhThucPhongVan.Online, kq.HinhThucPhongVan);
        Assert.Single(email.DaGui);
    }

    [Fact]
    public async Task KetQua_ChuaMoiPhongVan_BiChan()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true }));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task KetQua_TiepNhan_TruDungMotSlot()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 2);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var kq = await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest
        {
            TiepNhan = true,
            KetQuaPhongVan = "Đạt yêu cầu"
        });

        Assert.Equal(TrangThaiHoSoUngTuyen.TiepNhan, kq.TrangThai);
        Assert.Equal(1, kq.SoLuongConLai);
        Assert.Equal(1, kq.PhienBan);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(1, baiSau.SoLuongConLai);
        Assert.Equal(TrangThaiTuyen.DangTuyen, baiSau.TrangThaiTuyen);
    }

    [Fact]
    public async Task KetQua_TiepNhan_HetSlot_TuDongDongBai()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 1, conLai: 1);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var kq = await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true });

        Assert.Equal(0, kq.SoLuongConLai);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(TrangThaiTuyen.DaDong, baiSau.TrangThaiTuyen);
    }

    [Fact]
    public async Task KetQua_TiepNhan_KhiDaHetSlot_KhongTruAm()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 1, conLai: 0);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var ex = await Assert.ThrowsAsync<AppException>(() =>
            service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest { TiepNhan = true }));

        Assert.Equal(409, ex.StatusCode);

        var baiSau = await c.Db.BaiTuyenDungs.AsNoTracking().FirstAsync(b => b.Id == bai.Id);
        Assert.Equal(0, baiSau.SoLuongConLai);
        Assert.Equal(0, baiSau.PhienBan);
    }

    [Fact]
    public async Task KetQua_TuChoi_KhongTruSlot_VaLuuLyDo()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c, soLuong: 2, conLai: 2);
        var hoSo = await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.MoiPV);

        var service = TaoUngTuyenService(c, NguoiDungDn(c));

        var kq = await service.KetQuaPhongVanAsync(hoSo.Id, new KetQuaPhongVanRequest
        {
            TiepNhan = false,
            LyDoTuChoi = "Chưa đáp ứng yêu cầu chuyên môn"
        });

        Assert.Equal(TrangThaiHoSoUngTuyen.TuChoi, kq.TrangThai);
        Assert.Equal(2, kq.SoLuongConLai);

        var hoSoSau = await c.Db.HoSoUngTuyens.AsNoTracking().FirstAsync(h => h.Id == hoSo.Id);
        Assert.Equal("Chưa đáp ứng yêu cầu chuyên môn", hoSoSau.LyDoTuChoi);
    }

    [Fact]
    public async Task DanhSachHoSo_SinhVienChiThayHoSoCuaMinh()
    {
        var c = await ChuanBiAsync();
        var bai = await TaoBaiDaDuyetAsync(c);
        await TaoHoSoAsync(c, bai, TrangThaiHoSoUngTuyen.ChoDuyet);

        // Hồ sơ của sinh viên khác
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

        c.Db.HoSoUngTuyens.Add(new HoSoUngTuyen
        {
            MaSinhVien = svKhac.Id,
            MaBai = bai.Id,
            TrangThai = TrangThaiHoSoUngTuyen.ChoDuyet,
            NgayNop = DateTime.UtcNow
        });
        await c.Db.SaveChangesAsync();

        var service = TaoUngTuyenService(c, SinhVienCua(c));
        var kq = await service.DanhSachAsync(new HoSoUngTuyenQuery());

        Assert.Single(kq.Items);
        Assert.Equal("SV0001", kq.Items[0].MaSoSinhVien);
    }
}

internal sealed class FakeAuditLogger : IAuditLogger
{
    public List<(string HanhDong, string TenBang, string MaBanGhi)> DaGhi { get; } = new();

    public Task GhiAsync(
        string hanhDong,
        string tenBang,
        string maBanGhi,
        string? moTa = null,
        object? giaTriCu = null,
        object? giaTriMoi = null,
        string? maNguoiDung = null,
        string? ip = null,
        CancellationToken cancellationToken = default)
    {
        DaGhi.Add((hanhDong, tenBang, maBanGhi));
        return Task.CompletedTask;
    }
}

internal sealed class FakeEmailSender : IEmailSender
{
    public List<string> DaGui { get; } = new();

    public Task<bool> GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken cancellationToken = default)
    {
        DaGui.Add(denEmail);
        return Task.FromResult(true);
    }
}
