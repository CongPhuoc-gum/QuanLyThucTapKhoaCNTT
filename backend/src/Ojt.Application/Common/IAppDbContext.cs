using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Ojt.Domain.Entities;

namespace Ojt.Application.Common;

/// <summary>
/// Truy cập DbContext từ tầng Application (không phụ thuộc implementation).
/// </summary>
public interface IAppDbContext
{
    DbSet<NguoiDung> NguoiDungs { get; }
    DbSet<SinhVien> SinhViens { get; }
    DbSet<GiangVien> GiangViens { get; }
    DbSet<GiaoVu> GiaoVus { get; }
    DbSet<DoanhNghiep> DoanhNghieps { get; }
    DbSet<NhanVienDn> NhanVienDns { get; }
    DbSet<Ojt.Domain.Entities.DeXuatDoanhNghiep> DeXuatDoanhNghieps { get; }
    DbSet<YeuCauThemSlot> YeuCauThemSlots { get; }
    DbSet<DonSv> DonSvs { get; }
    DbSet<DiemThanhPhan> DiemThanhPhans { get; }
    DbSet<HoiDong> HoiDongs { get; }
    DbSet<HoiDongThanhVien> HoiDongThanhViens { get; }
    DbSet<HoiDongSinhVien> HoiDongSinhViens { get; }
    DbSet<DiemHoiDong> DiemHoiDongs { get; }
    DbSet<FeedbackDn> FeedbackDns { get; }
    DbSet<LichSuThuDn> LichSuThuDns { get; }
    DbSet<NhatKyHeThong> NhatKyHeThongs { get; }
    DbSet<LanImport> LanImports { get; }

    // P2 — đợt thực tập, tuyển dụng, ứng tuyển
    DbSet<DotOjt> DotOjts { get; }
    DbSet<DotThanhPhanDiem> DotThanhPhanDiems { get; }
    DbSet<BieuMau> BieuMaus { get; }
    DbSet<MucBieuMau> MucBieuMaus { get; }
    DbSet<DanhMucKyNang> DanhMucKyNangs { get; }
    DbSet<BaiTuyenDung> BaiTuyenDungs { get; }
    DbSet<YeuCauKyNang> YeuCauKyNangs { get; }
    DbSet<YeuCauNgoaiNgu> YeuCauNgoaiNgus { get; }
    DbSet<HoSoUngTuyen> HoSoUngTuyens { get; }
    DbSet<HoSoCaNhan> HoSoCaNhans { get; }
    DbSet<HocPhan> HocPhans { get; }
    DbSet<DangKyMon> DangKyMons { get; }
    DbSet<Nganh> Nganhs { get; }

    // P3 — phiên thực tập, nhật ký, bài nộp, DN ngoài, hồ sơ SV
    DbSet<PhienOjt> PhienOjts { get; }
    DbSet<NhatKyTuan> NhatKyTuans { get; }
    DbSet<LichBaoCao> LichBaoCaos { get; }
    DbSet<BaiNop> BaiNops { get; }
    DbSet<ToTrinhDoanhNghiepNgoai> ToTrinhDoanhNghiepNgoais { get; }
    DbSet<ChungChiNgoaiNgu> ChungChiNgoaiNgus { get; }
    DbSet<KyNang> KyNangs { get; }
    DbSet<KinhNghiem> KinhNghiems { get; }

    // P4 — rubric & chấm điểm
    DbSet<BoRubric> BoRubrics { get; }
    DbSet<TieuChiRubric> TieuChiRubrics { get; }
    DbSet<DanhGiaThucTap> DanhGiaThucTaps { get; }
    DbSet<DanhGiaSanPham> DanhGiaSanPhams { get; }
    DbSet<DiemTongKet> DiemTongKets { get; }

    // P5 — thông báo
    DbSet<ThongBao> ThongBaos { get; }
    DbSet<HangDoiMail> HangDoiMails { get; }

    /// <summary>Dùng để mở transaction khi trừ slot tuyển dụng (P2.5).</summary>
    DatabaseFacade Database { get; }

    /// <summary>Theo dõi entity đang chờ ghi — dùng để dọn dẹp khi một dòng import lỗi.</summary>
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
