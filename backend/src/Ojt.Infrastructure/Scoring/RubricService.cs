using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Quản lý bộ rubric theo đợt (P4.1): tổng trọng số phải bằng 100; bộ đã có phiếu chấm
/// thì không cho sửa/xoá cấu trúc để không làm sai lệch điểm đã chấm.
/// </summary>
public class RubricService : IRubricService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public RubricService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<PagedResult<BoRubricResponse>> DanhSachAsync(RubricQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.BoRubrics.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(x => x.MaDot == query.MaDot);
        else if (query.MauChuan.HasValue)
            q = query.MauChuan.Value ? q.Where(x => x.MaDot == null) : q.Where(x => x.MaDot != null);

        if (!string.IsNullOrWhiteSpace(query.Loai))
            q = q.Where(x => x.Loai == query.Loai);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(x => x.TrangThai == query.TrangThai);

        var total = await q.CountAsync(cancellationToken);

        var daSuDung = await _db.DanhGiaThucTaps.AsNoTracking().Select(x => x.MaBoRubric)
            .Union(_db.DanhGiaSanPhams.AsNoTracking().Select(x => x.MaBoRubric))
            .ToListAsync(cancellationToken);

        var items = await q
            .OrderBy(x => x.Loai).ThenBy(x => x.TenBo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new BoRubricResponse
            {
                MaBoRubric = x.Id,
                MaDot = x.MaDot,
                TenDot = x.DotOjt != null ? x.DotOjt.TenDot : null,
                Loai = x.Loai,
                TenBo = x.TenBo,
                MoTa = x.MoTa,
                TrangThai = x.TrangThai,
                NguoiTao = x.NguoiTao,
                TieuChis = x.TieuChis
                    .OrderBy(t => t.ThuTu)
                    .Select(t => new TieuChiRubricResponse
                    {
                        MaTieuChi = t.Id,
                        TenTieuChi = t.TenTieuChi,
                        MoTa = t.MoTa,
                        TrongSo = t.TrongSo,
                        ThuTu = t.ThuTu
                    })
                    .ToList(),
                TongTrongSo = x.TieuChis.Sum(t => t.TrongSo),
                SoTieuChi = x.TieuChis.Count,
                DaSuDung = daSuDung.Contains(x.Id),
                NgayTao = x.NgayTao,
                NgaySua = x.NgaySua
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BoRubricResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<BoRubricResponse> ChiTietAsync(string maBoRubric, CancellationToken cancellationToken = default)
    {
        var bo = await _db.BoRubrics.AsNoTracking()
            .Include(x => x.DotOjt)
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        return Map(bo, await DaSuDungAsync(bo.Id, cancellationToken));
    }

    public async Task<BoRubricResponse> TaoAsync(TaoBoRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        // MaDot trống = mẫu chuẩn TBM tạo sẵn (chọn gắn vào đợt lúc Tạo đợt); ngược lại gắn thẳng vào đợt.
        DotOjt? dot = null;
        if (!string.IsNullOrWhiteSpace(request.MaDot))
        {
            dot = await _db.DotOjts.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.MaDot, cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

            if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
                throw AppException.Conflict("Đợt đã khóa, không thể tạo bộ rubric.");
        }

        var bo = new BoRubric
        {
            MaDot = dot?.Id,
            Loai = request.Loai,
            TenBo = request.TenBo.Trim(),
            MoTa = request.MoTa?.Trim(),
            TrangThai = string.IsNullOrWhiteSpace(request.TrangThai)
                ? TrangThaiBoRubric.DangHoatDong
                : request.TrangThai!,
            NguoiTao = _currentUser.MaNguoiDung
        };

        for (var i = 0; i < request.TieuChis.Count; i++)
        {
            var tc = request.TieuChis[i];
            bo.TieuChis.Add(new TieuChiRubric
            {
                MaBoRubric = bo.Id,
                TenTieuChi = tc.TenTieuChi.Trim(),
                MoTa = tc.MoTa?.Trim(),
                TrongSo = tc.TrongSo,
                ThuTu = tc.ThuTu ?? i + 1
            });
        }

        _db.BoRubrics.Add(bo);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.BoRubric, bo.Id,
            moTa: $"Tạo bộ rubric {bo.TenBo} ({bo.Loai})",
            giaTriMoi: new
            {
                bo.MaDot,
                bo.Loai,
                bo.TenBo,
                bo.TrangThai,
                TieuChis = bo.TieuChis.Select(t => new { t.Id, t.TenTieuChi, t.TrongSo, t.ThuTu })
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    public async Task<BoRubricResponse> NhanBanAsync(NhanBanBoRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var nguon = await _db.BoRubrics.AsNoTracking()
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == request.MaBoRubricNguon, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric nguồn.");

        // Nguồn là mẫu chuẩn (chưa gắn đợt): bắt buộc chọn đợt đích; bản gắn vào đợt dùng ngay
        // (giữ trạng thái của mẫu, giữ tên mẫu) thay vì rơi về bản nháp như nhân bản từ đợt khác.
        var laTuMauChuan = nguon.MaDot == null;
        var maDotDich = string.IsNullOrWhiteSpace(request.MaDotDich) ? nguon.MaDot : request.MaDotDich.Trim();
        if (string.IsNullOrWhiteSpace(maDotDich))
            throw new AppException("Bộ nguồn là mẫu chuẩn chưa gắn đợt — phải chọn đợt đích để nhân bản.", 422);
        var dotDich = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == maDotDich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt đích.");
        if (dotDich.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đích đã khóa, không thể nhân bản bộ rubric.");

        var tenMoi = string.IsNullOrWhiteSpace(request.TenBoMoi)
            ? (laTuMauChuan ? nguon.TenBo : nguon.TenBo.Length + 12 <= 150 ? $"{nguon.TenBo} (bản nháp)" : nguon.TenBo[..138] + " (bản nháp)")
            : request.TenBoMoi.Trim();

        var banSao = new BoRubric
        {
            MaDot = dotDich.Id,
            Loai = nguon.Loai,
            TenBo = tenMoi,
            MoTa = nguon.MoTa,
            TrangThai = laTuMauChuan ? nguon.TrangThai : TrangThaiBoRubric.NgungHoatDong,
            NguoiTao = _currentUser.MaNguoiDung
        };
        foreach (var tc in nguon.TieuChis.OrderBy(t => t.ThuTu))
        {
            banSao.TieuChis.Add(new TieuChiRubric
            {
                MaBoRubric = banSao.Id,
                TenTieuChi = tc.TenTieuChi,
                MoTa = tc.MoTa,
                TrongSo = tc.TrongSo,
                ThuTu = tc.ThuTu
            });
        }

        _db.BoRubrics.Add(banSao);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.BoRubric, banSao.Id,
            moTa: $"Nhân bản bộ rubric {nguon.TenBo} sang đợt {dotDich.TenDot} (bản nháp)",
            giaTriMoi: new { banSao.MaDot, banSao.Loai, banSao.TenBo, banSao.TrangThai, MaBoNguon = nguon.Id },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(banSao.Id, cancellationToken);
    }

    public async Task<BoRubricResponse> SuaAsync(string maBoRubric, SuaBoRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        await KiemTraChoPhepSuaAsync(bo, cancellationToken);

        var truoc = new
        {
            bo.TenBo,
            bo.MoTa,
            TieuChis = bo.TieuChis.OrderBy(t => t.ThuTu)
                .Select(t => new { t.TenTieuChi, t.TrongSo, t.ThuTu }).ToList()
        };

        bo.TenBo = request.TenBo.Trim();
        bo.MoTa = request.MoTa?.Trim();

        if (request.TieuChis is not null)
        {
            foreach (var cu in bo.TieuChis.ToList())
            {
                cu.DaXoa = true;
                cu.NgaySua = DateTime.UtcNow;
            }

            for (var i = 0; i < request.TieuChis.Count; i++)
            {
                var tc = request.TieuChis[i];
                bo.TieuChis.Add(new TieuChiRubric
                {
                    MaBoRubric = bo.Id,
                    TenTieuChi = tc.TenTieuChi.Trim(),
                    MoTa = tc.MoTa?.Trim(),
                    TrongSo = tc.TrongSo,
                    ThuTu = tc.ThuTu ?? i + 1
                });
            }
        }

        bo.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BoRubric, bo.Id,
            moTa: "Cập nhật bộ rubric",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                bo.TenBo,
                bo.MoTa,
                TieuChis = bo.TieuChis.Where(t => !t.DaXoa).OrderBy(t => t.ThuTu)
                    .Select(t => new { t.TenTieuChi, t.TrongSo, t.ThuTu }).ToList()
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    public async Task<BoRubricResponse> DoiTrangThaiAsync(string maBoRubric, DoiTrangThaiBoRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        if (bo.TrangThai == request.TrangThai)
            throw AppException.Conflict($"Bộ rubric đã ở trạng thái {request.TrangThai}.");

        if (request.TrangThai == TrangThaiBoRubric.DangHoatDong)
        {
            var tong = bo.TieuChis.Where(t => !t.DaXoa).Sum(t => t.TrongSo);
            if (bo.TieuChis.Count(t => !t.DaXoa) == 0 || tong != GioiHanP4.TongTrongSo)
                throw AppException.Conflict(
                    $"Không thể kích hoạt: tổng trọng số tiêu chí phải bằng {GioiHanP4.TongTrongSo} (hiện {tong}).");
        }

        var truoc = bo.TrangThai;
        bo.TrangThai = request.TrangThai;
        bo.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BoRubric, bo.Id,
            moTa: "Đổi trạng thái bộ rubric",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { bo.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    public async Task XoaAsync(string maBoRubric, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        await KiemTraChoPhepSuaAsync(bo, cancellationToken);

        bo.DaXoa = true;
        bo.NgaySua = DateTime.UtcNow;

        foreach (var tc in bo.TieuChis)
        {
            tc.DaXoa = true;
            tc.NgaySua = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.BoRubric, bo.Id,
            moTa: "Xoá mềm bộ rubric",
            giaTriCu: new { bo.MaDot, bo.Loai, bo.TenBo },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task<BoRubricResponse> ThemTieuChiAsync(string maBoRubric, TieuChiRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        await KiemTraChoPhepSuaAsync(bo, cancellationToken);

        var dangCo = bo.TieuChis.Where(t => !t.DaXoa).ToList();
        KiemTraTongTrongSo(dangCo.Sum(t => t.TrongSo) + request.TrongSo);

        var moi = new TieuChiRubric
        {
            MaBoRubric = bo.Id,
            TenTieuChi = request.TenTieuChi.Trim(),
            MoTa = request.MoTa?.Trim(),
            TrongSo = request.TrongSo,
            ThuTu = request.ThuTu ?? (dangCo.Count == 0 ? 1 : dangCo.Max(t => t.ThuTu) + 1)
        };

        _db.TieuChiRubrics.Add(moi);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.TieuChiRubric, moi.Id,
            moTa: $"Thêm tiêu chí {moi.TenTieuChi} vào bộ rubric {bo.TenBo}",
            giaTriMoi: new { moi.MaBoRubric, moi.TenTieuChi, moi.TrongSo, moi.ThuTu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    public async Task<BoRubricResponse> SuaTieuChiAsync(string maBoRubric, string maTieuChi, TieuChiRubricRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        await KiemTraChoPhepSuaAsync(bo, cancellationToken);

        var tc = bo.TieuChis.FirstOrDefault(x => x.Id == maTieuChi && !x.DaXoa)
            ?? throw AppException.NotFound("Không tìm thấy tiêu chí trong bộ rubric.");

        var tongKhac = bo.TieuChis.Where(x => !x.DaXoa && x.Id != tc.Id).Sum(x => x.TrongSo);
        KiemTraTongTrongSo(tongKhac + request.TrongSo);

        var truoc = new { tc.TenTieuChi, tc.MoTa, tc.TrongSo, tc.ThuTu };

        tc.TenTieuChi = request.TenTieuChi.Trim();
        tc.MoTa = request.MoTa?.Trim();
        tc.TrongSo = request.TrongSo;
        tc.ThuTu = request.ThuTu ?? tc.ThuTu;
        tc.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.TieuChiRubric, tc.Id,
            moTa: "Cập nhật tiêu chí rubric",
            giaTriCu: truoc,
            giaTriMoi: new { tc.TenTieuChi, tc.MoTa, tc.TrongSo, tc.ThuTu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    public async Task<BoRubricResponse> XoaTieuChiAsync(string maBoRubric, string maTieuChi, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

        var bo = await _db.BoRubrics
            .Include(x => x.TieuChis)
            .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        await KiemTraChoPhepSuaAsync(bo, cancellationToken);

        var tc = bo.TieuChis.FirstOrDefault(x => x.Id == maTieuChi && !x.DaXoa)
            ?? throw AppException.NotFound("Không tìm thấy tiêu chí trong bộ rubric.");

        tc.DaXoa = true;
        tc.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.TieuChiRubric, tc.Id,
            moTa: "Xoá mềm tiêu chí rubric",
            giaTriCu: new { tc.TenTieuChi, tc.TrongSo, tc.ThuTu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bo.Id, cancellationToken);
    }

    private void YeuCauQuanLyDaoTao()
    {
        // Gồm cả Trưởng bộ môn (kể cả kiêm nhiệm qua CacVaiTro) — TBM tạo đợt và gắn mẫu chấm điểm luôn trong wizard.
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.Admin or VaiTro.GiaoVu or VaiTro.TrungBoMon))
            throw AppException.Forbidden("Chỉ Admin, Giáo vụ hoặc Trưởng bộ môn được quản lý bộ rubric.");
    }

    private static void KiemTraTongTrongSo(int tong)
    {
        if (tong > GioiHanP4.TongTrongSo)
        {
            throw new AppException(
                $"Tổng trọng số các tiêu chí không được vượt quá {GioiHanP4.TongTrongSo} (hiện {tong}).",
                422);
        }
    }

    private async Task KiemTraChoPhepSuaAsync(BoRubric bo, CancellationToken cancellationToken)
    {
        if (await DaSuDungAsync(bo.Id, cancellationToken))
            throw AppException.Conflict("Bộ rubric đã được dùng để chấm điểm, không thể sửa hoặc xoá.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == bo.MaDot, cancellationToken);

        if (dot is not null && dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể sửa bộ rubric.");
    }

    private async Task<bool> DaSuDungAsync(string maBoRubric, CancellationToken cancellationToken)
        => await _db.DanhGiaThucTaps.AsNoTracking().AnyAsync(x => x.MaBoRubric == maBoRubric, cancellationToken)
           || await _db.DanhGiaSanPhams.AsNoTracking().AnyAsync(x => x.MaBoRubric == maBoRubric, cancellationToken);

    private static BoRubricResponse Map(BoRubric bo, bool daSuDung) => new()
    {
        MaBoRubric = bo.Id,
        MaDot = bo.MaDot,
        TenDot = bo.DotOjt?.TenDot,
        Loai = bo.Loai,
        TenBo = bo.TenBo,
        MoTa = bo.MoTa,
        TrangThai = bo.TrangThai,
        NguoiTao = bo.NguoiTao,
        TieuChis = bo.TieuChis
            .Where(t => !t.DaXoa)
            .OrderBy(t => t.ThuTu)
            .Select(t => new TieuChiRubricResponse
            {
                MaTieuChi = t.Id,
                TenTieuChi = t.TenTieuChi,
                MoTa = t.MoTa,
                TrongSo = t.TrongSo,
                ThuTu = t.ThuTu
            })
            .ToList(),
        TongTrongSo = bo.TieuChis.Where(t => !t.DaXoa).Sum(t => t.TrongSo),
        SoTieuChi = bo.TieuChis.Count(t => !t.DaXoa),
        DaSuDung = daSuDung,
        NgayTao = bo.NgayTao,
        NgaySua = bo.NgaySua
    };
}
