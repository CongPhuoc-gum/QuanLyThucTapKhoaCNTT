using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>Nghiệp vụ đợt thực tập (P2.1).</summary>
public class DotOjtService : IDotOjtService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public DotOjtService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<PagedResult<DotOjtResponse>> DanhSachAsync(DotOjtQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.DotOjts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(d => d.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.NamHoc))
            q = q.Where(d => d.NamHoc == query.NamHoc);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(d => d.TenDot.ToLower().Contains(tk) || d.HocKy.ToLower().Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(d => d.NgayBatDau)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DotOjtResponse
            {
                MaDot = d.Id,
                TenDot = d.TenDot,
                HocKy = d.HocKy,
                NamHoc = d.NamHoc,
                NgayBatDau = d.NgayBatDau,
                NgayKetThuc = d.NgayKetThuc,
                HanUngTuyen = d.HanUngTuyen,
                NgayChotDanhSach = d.NgayChotDanhSach,
                NgayBatDauThucTap = d.NgayBatDauThucTap,
                NgayKetThucThucTap = d.NgayKetThucThucTap,
                NgayCongBoDiem = d.NgayCongBoDiem,
                TrangThai = d.TrangThai,
                TrongSoDiemDoanhNghiep = d.TrongSoDiemDoanhNghiep,
                TrongSoGiangVien = d.TrongSoGiangVien,
                GhiChu = d.GhiChu,
                SoBaiTuyenDung = _db.BaiTuyenDungs.Count(b => b.MaDot == d.Id),
                SoDangKyHocKyDoanhNghiep = _db.DangKyMons.Count(k => k.MaDot == d.Id
                    && k.HocPhan != null && k.HocPhan.LoaiMon == LoaiHocPhan.HocKyDoanhNghiep),
                SoDangKyThucTapTotNghiep = _db.DangKyMons.Count(k => k.MaDot == d.Id
                    && k.HocPhan != null && k.HocPhan.LoaiMon == LoaiHocPhan.ThucTapTotNghiep),
                NgayTao = d.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<DotOjtResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DotOjtResponse> ChiTietAsync(string maDot, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task<DotOjtResponse> TaoAsync(TaoDotOjtRequest request, CancellationToken cancellationToken = default)
    {
        var hocKy = request.HocKy.Trim();
        var namHoc = request.NamHoc.Trim();

        // UNIQUE (hoc_ky, nam_hoc) — kiểm tra cả bản ghi đã xoá mềm vì ràng buộc DB là unique toàn phần
        var daCo = await _db.DotOjts.IgnoreQueryFilters()
            .AnyAsync(d => d.HocKy == hocKy && d.NamHoc == namHoc, cancellationToken);

        if (daCo)
            throw AppException.Conflict($"Đợt {hocKy} năm học {namHoc} đã tồn tại.");

        // Mặc định sinh viên có 1 tháng kể từ ngày bắt đầu đợt để ứng tuyển;
        // ngày chốt danh sách mặc định trùng hạn ứng tuyển.
        var hanUngTuyen = request.HanUngTuyen ?? request.NgayBatDau.AddMonths(1);

        var dot = new DotOjt
        {
            TenDot = request.TenDot.Trim(),
            HocKy = hocKy,
            NamHoc = namHoc,
            NgayBatDau = request.NgayBatDau,
            NgayKetThuc = request.NgayKetThuc,
            HanUngTuyen = hanUngTuyen,
            NgayChotDanhSach = request.NgayChotDanhSach ?? hanUngTuyen,
            NgayBatDauThucTap = request.NgayBatDauThucTap,
            NgayKetThucThucTap = request.NgayKetThucThucTap,
            NgayCongBoDiem = request.NgayCongBoDiem,
            TrangThai = TrangThaiDotOjt.ChuanBi,
            TrongSoDiemDoanhNghiep = request.TrongSoDiemDoanhNghiep,
            TrongSoGiangVien = request.TrongSoGiangVien,
            NguoiTao = _currentUser.MaNguoiDung,
            GhiChu = request.GhiChu
        };

        _db.DotOjts.Add(dot);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DotOjt, dot.Id,
            moTa: $"Tạo đợt thực tập {dot.TenDot}",
            giaTriMoi: new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(dot, 0, 0, 0);
    }

    public async Task<DotOjtResponse> SuaAsync(string maDot, SuaDotOjtRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể sửa.");

        var hocKy = request.HocKy.Trim();
        var namHoc = request.NamHoc.Trim();

        var trungDotKhac = await _db.DotOjts.IgnoreQueryFilters()
            .AnyAsync(d => d.Id != maDot && d.HocKy == hocKy && d.NamHoc == namHoc, cancellationToken);

        if (trungDotKhac)
            throw AppException.Conflict($"Đợt {hocKy} năm học {namHoc} đã tồn tại.");

        var truoc = new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.NgayBatDau, dot.NgayKetThuc, dot.TrongSoDiemDoanhNghiep };

        var hanUngTuyen = request.HanUngTuyen ?? request.NgayBatDau.AddMonths(1);

        dot.TenDot = request.TenDot.Trim();
        dot.HocKy = hocKy;
        dot.NamHoc = namHoc;
        dot.NgayBatDau = request.NgayBatDau;
        dot.NgayKetThuc = request.NgayKetThuc;
        dot.HanUngTuyen = hanUngTuyen;
        dot.NgayChotDanhSach = request.NgayChotDanhSach ?? hanUngTuyen;
        dot.NgayBatDauThucTap = request.NgayBatDauThucTap;
        dot.NgayKetThucThucTap = request.NgayKetThucThucTap;
        dot.NgayCongBoDiem = request.NgayCongBoDiem;
        dot.TrongSoDiemDoanhNghiep = request.TrongSoDiemDoanhNghiep;
        dot.TrongSoGiangVien = request.TrongSoGiangVien;
        dot.GhiChu = request.GhiChu;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DotOjt, dot.Id,
            moTa: "Cập nhật đợt thực tập",
            giaTriCu: truoc,
            giaTriMoi: new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.NgayBatDau, dot.NgayKetThuc, dot.TrongSoDiemDoanhNghiep },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task<DotOjtResponse> DoiTrangThaiAsync(string maDot, DoiTrangThaiDotRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == request.TrangThai)
            throw AppException.Conflict("Đợt đã ở trạng thái này.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể đổi trạng thái.");

        var truoc = dot.TrangThai;
        dot.TrangThai = request.TrangThai;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DotOjt, dot.Id,
            moTa: "Đổi trạng thái đợt thực tập",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { TrangThai = dot.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task XoaAsync(string maDot, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai != TrangThaiDotOjt.ChuanBi)
            throw AppException.Conflict("Chỉ xoá được đợt đang ở trạng thái Chuẩn bị.");

        var soBai = await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken);
        if (soBai > 0)
            throw AppException.Conflict($"Đợt đang có {soBai} bài tuyển dụng, không thể xoá.");

        dot.DaXoa = true;
        dot.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.DotOjt, dot.Id,
            moTa: "Xoá mềm đợt thực tập",
            giaTriCu: new { dot.TenDot, dot.HocKy, dot.NamHoc },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private static DotOjtResponse Map(DotOjt d, int soBai, int soDangKyHkdn, int soDangKyTttn) => new()
    {
        MaDot = d.Id,
        TenDot = d.TenDot,
        HocKy = d.HocKy,
        NamHoc = d.NamHoc,
        NgayBatDau = d.NgayBatDau,
        NgayKetThuc = d.NgayKetThuc,
        HanUngTuyen = d.HanUngTuyen,
        NgayChotDanhSach = d.NgayChotDanhSach,
        NgayBatDauThucTap = d.NgayBatDauThucTap,
        NgayKetThucThucTap = d.NgayKetThucThucTap,
        NgayCongBoDiem = d.NgayCongBoDiem,
        TrangThai = d.TrangThai,
        TrongSoDiemDoanhNghiep = d.TrongSoDiemDoanhNghiep,
        TrongSoGiangVien = d.TrongSoGiangVien,
        GhiChu = d.GhiChu,
        SoBaiTuyenDung = soBai,
        SoDangKyHocKyDoanhNghiep = soDangKyHkdn,
        SoDangKyThucTapTotNghiep = soDangKyTttn,
        NgayTao = d.NgayTao
    };

    private async Task<int> DemDangKyAsync(string maDot, string loaiMon, CancellationToken cancellationToken)
        => await _db.DangKyMons.AsNoTracking()
            .CountAsync(d => d.MaDot == maDot && d.HocPhan != null && d.HocPhan.LoaiMon == loaiMon, cancellationToken);
}
