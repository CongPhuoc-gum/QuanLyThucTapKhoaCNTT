using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Lịch nộp báo cáo theo đợt: mỗi đợt chỉ một lịch cho mỗi loại, giáo vụ khóa/mở hạn nộp (P3.4).
/// </summary>
public class LichBaoCaoService : ILichBaoCaoService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public LichBaoCaoService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<PagedResult<LichBaoCaoResponse>> DanhSachAsync(LichBaoCaoQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.LichBaoCaos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(l => l.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.Loai))
            q = q.Where(l => l.Loai == query.Loai);

        if (query.DaKhoa.HasValue)
            q = q.Where(l => l.DaKhoa == query.DaKhoa.Value);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(l => l.HanNop)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LichBaoCaoResponse
            {
                MaLich = l.Id,
                MaDot = l.MaDot,
                TenDot = l.DotOjt != null ? l.DotOjt.TenDot : null,
                Loai = l.Loai,
                TieuDe = l.TieuDe,
                MoTa = l.MoTa,
                FileMauUrl = l.FileMauUrl,
                NgayBatDauNop = l.NgayBatDauNop,
                HanNop = l.HanNop,
                BatBuoc = l.BatBuoc,
                DaKhoa = l.DaKhoa,
                QuaHan = l.HanNop < DateTime.UtcNow && !l.DaKhoa,
                SoBaiNop = _db.BaiNops.Count(b => b.MaLich == l.Id),
                NguoiTao = l.NguoiTao,
                NgayTao = l.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<LichBaoCaoResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<LichBaoCaoResponse> ChiTietAsync(string maLich, CancellationToken cancellationToken = default)
    {
        var lich = await _db.LichBaoCaos.AsNoTracking()
            .Include(l => l.DotOjt)
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        return Map(lich, await _db.BaiNops.CountAsync(b => b.MaLich == maLich, cancellationToken));
    }

    public async Task<LichBaoCaoResponse> TaoAsync(TaoLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể tạo lịch nộp.");

        // UNIQUE (ma_dot, loai) là ràng buộc toàn phần
        var daCo = await _db.LichBaoCaos.IgnoreQueryFilters()
            .AnyAsync(l => l.MaDot == dot.Id && l.Loai == request.Loai, cancellationToken);

        if (daCo)
            throw AppException.Conflict($"Đợt này đã có lịch loại {request.Loai}.");

        var lich = new LichBaoCao
        {
            MaDot = dot.Id,
            Loai = request.Loai,
            TieuDe = request.TieuDe.Trim(),
            MoTa = request.MoTa?.Trim(),
            FileMauUrl = request.FileMauUrl?.Trim(),
            NgayBatDauNop = request.NgayBatDauNop,
            HanNop = request.HanNop,
            BatBuoc = request.BatBuoc,
            DaKhoa = false,
            NguoiTao = _currentUser.MaNguoiDung
        };

        _db.LichBaoCaos.Add(lich);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.LichBaoCao, lich.Id,
            moTa: $"Tạo lịch nộp {lich.TieuDe}",
            giaTriMoi: new { lich.MaDot, lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task<LichBaoCaoResponse> SuaAsync(string maLich, SuaLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        var lich = await _db.LichBaoCaos
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch đã khóa, không thể sửa. Hãy mở khóa trước.");

        if (lich.Loai != request.Loai)
        {
            var daCo = await _db.LichBaoCaos.IgnoreQueryFilters()
                .AnyAsync(l => l.Id != lich.Id && l.MaDot == lich.MaDot && l.Loai == request.Loai, cancellationToken);

            if (daCo)
                throw AppException.Conflict($"Đợt này đã có lịch loại {request.Loai}.");
        }

        var truoc = new { lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc };

        lich.Loai = request.Loai;
        lich.TieuDe = request.TieuDe.Trim();
        lich.MoTa = request.MoTa?.Trim();
        lich.FileMauUrl = request.FileMauUrl?.Trim();
        lich.NgayBatDauNop = request.NgayBatDauNop;
        lich.HanNop = request.HanNop;
        lich.BatBuoc = request.BatBuoc;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.LichBaoCao, lich.Id,
            moTa: "Cập nhật lịch nộp báo cáo",
            giaTriCu: truoc,
            giaTriMoi: new { lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task<LichBaoCaoResponse> DoiKhoaAsync(string maLich, DoiKhoaLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        var lich = await _db.LichBaoCaos
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        if (lich.DaKhoa == request.DaKhoa)
            throw AppException.Conflict(request.DaKhoa ? "Lịch đã ở trạng thái khóa." : "Lịch đang mở.");

        lich.DaKhoa = request.DaKhoa;

        // Khi khóa lịch, các bài nộp muộn đang chờ xử lý chuyển sang trạng thái Khoa (đóng băng)
        var soBaiNopMuon = 0;
        if (request.DaKhoa)
        {
            var dsMuon = await _db.BaiNops
                .Where(b => b.MaLich == lich.Id && b.TrangThaiNop == TrangThaiNopBai.Muon)
                .ToListAsync(cancellationToken);

            foreach (var baiNop in dsMuon)
            {
                baiNop.TrangThaiNop = TrangThaiNopBai.Khoa;
                baiNop.NgaySua = DateTime.UtcNow;
            }

            soBaiNopMuon = dsMuon.Count;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            request.DaKhoa ? HanhDong.Sua : HanhDong.MoHan, TenBang.LichBaoCao, lich.Id,
            moTa: request.DaKhoa ? "Khóa lịch nộp báo cáo" : "Mở khóa lịch nộp báo cáo",
            giaTriCu: new { DaKhoa = !request.DaKhoa },
            giaTriMoi: new { lich.DaKhoa, SoBaiNopMuonChuyenKhoa = soBaiNopMuon, request.GhiChu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task XoaAsync(string maLich, CancellationToken cancellationToken = default)
    {
        var lich = await _db.LichBaoCaos
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch đã khóa, không thể xoá.");

        var soBaiNop = await _db.BaiNops.CountAsync(b => b.MaLich == maLich, cancellationToken);
        if (soBaiNop > 0)
            throw AppException.Conflict($"Lịch đã có {soBaiNop} bài nộp, không thể xoá.");

        lich.DaXoa = true;
        lich.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.LichBaoCao, lich.Id,
            moTa: "Xoá mềm lịch nộp báo cáo",
            giaTriCu: new { lich.MaDot, lich.Loai, lich.TieuDe },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private static LichBaoCaoResponse Map(LichBaoCao l, int soBaiNop) => new()
    {
        MaLich = l.Id,
        MaDot = l.MaDot,
        TenDot = l.DotOjt?.TenDot,
        Loai = l.Loai,
        TieuDe = l.TieuDe,
        MoTa = l.MoTa,
        FileMauUrl = l.FileMauUrl,
        NgayBatDauNop = l.NgayBatDauNop,
        HanNop = l.HanNop,
        BatBuoc = l.BatBuoc,
        DaKhoa = l.DaKhoa,
        QuaHan = l.HanNop < DateTime.UtcNow && !l.DaKhoa,
        SoBaiNop = soBaiNop,
        NguoiTao = l.NguoiTao,
        NgayTao = l.NgayTao
    };
}
