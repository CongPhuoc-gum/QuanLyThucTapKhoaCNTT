using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Audit.Dtos;
using Ojt.Application.Common;

namespace Ojt.Infrastructure.Audit;

/// <summary>Tra cứu nhật ký hệ thống (P5.2) — chỉ Admin/Giáo vụ (kiểm tra ở controller).</summary>
public class NhatKyHeThongService : INhatKyHeThongService
{
    private readonly IAppDbContext _db;

    public NhatKyHeThongService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<NhatKyHeThongResponse>> DanhSachAsync(
        NhatKyHeThongQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.NhatKyHeThongs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.TenBang))
            q = q.Where(x => x.TenBang == query.TenBang);

        if (!string.IsNullOrWhiteSpace(query.HanhDong))
            q = q.Where(x => x.HanhDong == query.HanhDong);

        if (!string.IsNullOrWhiteSpace(query.MaNguoiDung))
            q = q.Where(x => x.MaNguoiDung == query.MaNguoiDung);

        if (query.TuNgay.HasValue)
            q = q.Where(x => x.NgayTao >= query.TuNgay.Value);

        if (query.DenNgay.HasValue)
            q = q.Where(x => x.NgayTao <= query.DenNgay.Value);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tuKhoa = query.TuKhoa.Trim();
            q = q.Where(x =>
                (x.MoTa != null && x.MoTa.Contains(tuKhoa)) ||
                x.MaBanGhi.Contains(tuKhoa));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(x => x.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var maNguoiDungs = items
            .Where(x => !string.IsNullOrWhiteSpace(x.MaNguoiDung))
            .Select(x => x.MaNguoiDung!)
            .Distinct()
            .ToList();

        var nguoiDungs = await _db.NguoiDungs.AsNoTracking()
            .Where(x => maNguoiDungs.Contains(x.Id))
            .Select(x => new { x.Id, x.Email, x.HoTen })
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return new PagedResult<NhatKyHeThongResponse>
        {
            Items = items.Select(x =>
            {
                nguoiDungs.TryGetValue(x.MaNguoiDung ?? string.Empty, out var nguoiDung);
                return new NhatKyHeThongResponse
                {
                    MaNhatKy = x.Id,
                    MaNguoiDung = x.MaNguoiDung,
                    EmailNguoiDung = nguoiDung?.Email,
                    HoTenNguoiDung = nguoiDung?.HoTen,
                    HanhDong = x.HanhDong,
                    TenBang = x.TenBang,
                    MaBanGhi = x.MaBanGhi,
                    MoTa = x.MoTa,
                    GiaTriCu = x.GiaTriCu,
                    GiaTriMoi = x.GiaTriMoi,
                    DiaChiIp = x.DiaChiIp,
                    NgayTao = x.NgayTao
                };
            }).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<NhatKyHeThongResponse> ChiTietAsync(
        string maNhatKy,
        CancellationToken cancellationToken = default)
    {
        var x = await _db.NhatKyHeThongs.AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký hệ thống.");

        NguoiDungInfo? nguoiDung = null;
        if (!string.IsNullOrWhiteSpace(x.MaNguoiDung))
        {
            nguoiDung = await _db.NguoiDungs.AsNoTracking()
                .Where(n => n.Id == x.MaNguoiDung)
                .Select(n => new NguoiDungInfo(n.Email, n.HoTen))
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new NhatKyHeThongResponse
        {
            MaNhatKy = x.Id,
            MaNguoiDung = x.MaNguoiDung,
            EmailNguoiDung = nguoiDung?.Email,
            HoTenNguoiDung = nguoiDung?.HoTen,
            HanhDong = x.HanhDong,
            TenBang = x.TenBang,
            MaBanGhi = x.MaBanGhi,
            MoTa = x.MoTa,
            GiaTriCu = x.GiaTriCu,
            GiaTriMoi = x.GiaTriMoi,
            DiaChiIp = x.DiaChiIp,
            NgayTao = x.NgayTao
        };
    }

    private sealed record NguoiDungInfo(string Email, string HoTen);
}
