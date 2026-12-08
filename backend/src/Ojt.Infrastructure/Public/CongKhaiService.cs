using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Public;
using Ojt.Domain.Constants;

namespace Ojt.Infrastructure.Public;

/// <summary>
/// Truy vấn chỉ đọc cho trang chủ công khai. Dùng lại dữ liệu nghiệp vụ hiện có,
/// không thêm bảng và không trả thông tin liên hệ/dữ liệu cá nhân.
/// </summary>
public class CongKhaiService : ICongKhaiService
{
    private readonly IAppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public CongKhaiService(IAppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    /// <summary>Ngày hiện tại theo giờ Việt Nam (UTC+7, không có DST).</summary>
    private DateOnly HomNay
        => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime.AddHours(7));

    public async Task<TongQuanCongKhaiResponse> TongQuanAsync(CancellationToken cancellationToken = default)
    {
        var homNay = HomNay;

        return new TongQuanCongKhaiResponse
        {
            SoSinhVien = await _db.SinhViens.CountAsync(cancellationToken),
            SoDoanhNghiep = await _db.DoanhNghieps.CountAsync(cancellationToken),
            SoDotDangMo = await _db.DotOjts.CountAsync(
                d => d.TrangThai == TrangThaiDotOjt.ChuanBi || d.TrangThai == TrangThaiDotOjt.DangDienRa,
                cancellationToken),
            SoBaiDangTuyen = await _db.BaiTuyenDungs.CountAsync(
                b => b.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet
                     && b.TrangThaiTuyen == TrangThaiTuyen.DangTuyen
                     && b.SoLuongConLai > 0
                     && (b.HanNopUngTuyen == null || b.HanNopUngTuyen >= homNay)
                     && !_db.DotOjts.Any(d => d.Id == b.MaDot
                                              && (d.TrangThai == TrangThaiDotOjt.DaKetThuc
                                                  || d.TrangThai == TrangThaiDotOjt.DaKhoa)),
                cancellationToken)
        };
    }

    public async Task<List<DotOjtCongKhaiResponse>> DotDangMoAsync(
        int limit = 6,
        CancellationToken cancellationToken = default)
    {
        var soLuong = Math.Clamp(limit, 1, 12);
        var homNay = HomNay;

        return await _db.DotOjts.AsNoTracking()
            .Where(d => d.TrangThai == TrangThaiDotOjt.ChuanBi || d.TrangThai == TrangThaiDotOjt.DangDienRa)
            .OrderByDescending(d => d.NgayBatDau)
            .Take(soLuong)
            .Select(d => new DotOjtCongKhaiResponse
            {
                MaDot = d.Id,
                TenDot = d.TenDot,
                HocKy = d.HocKy,
                NamHoc = d.NamHoc,
                NgayBatDau = d.NgayBatDau,
                NgayKetThuc = d.NgayKetThuc,
                HanUngTuyen = d.HanUngTuyen,
                NgayBatDauThucTap = d.NgayBatDauThucTap,
                NgayKetThucThucTap = d.NgayKetThucThucTap,
                TrangThai = d.TrangThai,
                SoBaiTuyenDung = _db.BaiTuyenDungs.Count(b =>
                    b.MaDot == d.Id
                    && b.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet
                    && b.TrangThaiTuyen == TrangThaiTuyen.DangTuyen
                    && b.SoLuongConLai > 0
                    && (b.HanNopUngTuyen == null || b.HanNopUngTuyen >= homNay))
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<BaiTuyenDungCongKhaiResponse>> BaiTuyenDungAsync(
        int limit = 6,
        CancellationToken cancellationToken = default)
    {
        var soLuong = Math.Clamp(limit, 1, 12);
        var homNay = HomNay;

        return await _db.BaiTuyenDungs.AsNoTracking()
            .Where(b => b.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet
                        && b.TrangThaiTuyen == TrangThaiTuyen.DangTuyen
                        && b.SoLuongConLai > 0
                        && (b.HanNopUngTuyen == null || b.HanNopUngTuyen >= homNay)
                        && !_db.DotOjts.Any(d => d.Id == b.MaDot
                                                 && (d.TrangThai == TrangThaiDotOjt.DaKetThuc
                                                     || d.TrangThai == TrangThaiDotOjt.DaKhoa
                                                     || (d.HanUngTuyen != null && d.HanUngTuyen < homNay))))
            .OrderByDescending(b => b.NgayDuyet ?? b.NgayTao)
            .Take(soLuong)
            .Select(b => new BaiTuyenDungCongKhaiResponse
            {
                MaBai = b.Id,
                TenViTri = b.TenViTri,
                TenDoanhNghiep = _db.DoanhNghieps
                    .Where(d => d.Id == b.MaDoanhNghiep)
                    .Select(d => d.TenDoanhNghiep)
                    .FirstOrDefault() ?? string.Empty,
                LinhVuc = _db.DoanhNghieps
                    .Where(d => d.Id == b.MaDoanhNghiep)
                    .Select(d => d.LinhVuc)
                    .FirstOrDefault(),
                DiaDiem = b.DiaDiem,
                LoaiHinhLamViec = b.LoaiHinhLamViec,
                MucHoTro = b.MucHoTro,
                SoLuong = b.SoLuong,
                SoLuongConLai = b.SoLuongConLai,
                HanNopUngTuyen = _db.DotOjts
                    .Where(d => d.Id == b.MaDot
                                && d.HanUngTuyen != null
                                && (b.HanNopUngTuyen == null || d.HanUngTuyen < b.HanNopUngTuyen))
                    .Select(d => d.HanUngTuyen)
                    .FirstOrDefault() ?? b.HanNopUngTuyen,
                TenDot = _db.DotOjts
                    .Where(d => d.Id == b.MaDot)
                    .Select(d => d.TenDot)
                    .FirstOrDefault() ?? string.Empty,
                NgayTao = b.NgayTao,
                AnhLogo = _db.DoanhNghieps
                    .Where(d => d.Id == b.MaDoanhNghiep)
                    .Select(d => d.AnhLogo)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }
}
