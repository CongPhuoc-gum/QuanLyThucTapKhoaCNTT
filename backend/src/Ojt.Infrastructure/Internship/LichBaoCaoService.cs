using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Notifications;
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
    private readonly IThongBaoNotifier? _notifier;

    public LichBaoCaoService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IThongBaoNotifier? notifier = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _notifier = notifier;
    }

    // Đợt 2A: mốc chung do Trưởng bộ môn/Admin quản lý (kể cả kiêm nhiệm qua CacVaiTro); Giáo vụ chỉ xem.
    private string? VaiTroMocChung => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    private void YeuCauQuyenMocChung()
    {
        if (VaiTroMocChung is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được tạo/sửa/khóa/xóa mốc chung.");
    }

    private Task<string?> LayMaGiangVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.GiangViens.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<string?> KiemTraBieuMauAsync(string? maBieuMau, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maBieuMau)) return null;

        var coTonTai = await _db.BieuMaus
            .AnyAsync(b => b.Id == maBieuMau.Trim(), cancellationToken);
        if (!coTonTai)
        {
            throw new AppException(
                "Biểu mẫu không tồn tại.",
                422,
                new Dictionary<string, string[]> { ["maBieuMau"] = new[] { "Không tìm thấy biểu mẫu đã chọn." } });
        }

        return maBieuMau.Trim();
    }

    public async Task<PagedResult<LichBaoCaoResponse>> DanhSachAsync(LichBaoCaoQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.LichBaoCaos.AsNoTracking()
            .Include(l => l.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Include(l => l.BieuMau)
            .AsQueryable();

        // Đợt 2A: lịch riêng chỉ hiện với GVHD sở hữu hoặc người được xem toàn bộ; mốc chung hiện với mọi người.
        if (!LaXemToanBo)
        {
            var maGvCuaToi = _currentUser.IsInRole(VaiTro.GiangVien)
                ? await LayMaGiangVienCuaToiAsync(cancellationToken)
                : null;

            q = maGvCuaToi is null
                ? q.Where(l => l.MaGiangVien == null)
                : q.Where(l => l.MaGiangVien == null || l.MaGiangVien == maGvCuaToi);
        }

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
                MaGiangVien = l.MaGiangVien,
                TenGiangVien = l.GiangVien != null && l.GiangVien.NguoiDung != null ? l.GiangVien.NguoiDung.HoTen : null,
                MaBieuMau = l.MaBieuMau,
                TenBieuMau = l.BieuMau != null ? l.BieuMau.TenBieuMau : null,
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
            .Include(l => l.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Include(l => l.BieuMau)
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        // Lịch riêng của GVHD khác → 404 (ẩn tồn tại) trừ người được xem toàn bộ.
        if (lich.MaGiangVien is not null && !LaXemToanBo)
        {
            var maGvCuaToi = _currentUser.IsInRole(VaiTro.GiangVien)
                ? await LayMaGiangVienCuaToiAsync(cancellationToken)
                : null;
            if (lich.MaGiangVien != maGvCuaToi)
                throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");
        }

        return Map(lich, await _db.BaiNops.CountAsync(b => b.MaLich == maLich, cancellationToken));
    }

    public async Task<LichBaoCaoResponse> TaoAsync(TaoLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenMocChung();

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể tạo lịch nộp.");

        // Mốc chung: 1 lịch / (đợt, loại) — kiểm tra cả bản ghi đã xoá mềm vì partial unique chỉ chặn bản ghi chưa xoá;
        // giữ semantics cũ là báo trùng kể cả bản ghi đã xoá mềm.
        var daCo = await _db.LichBaoCaos.IgnoreQueryFilters()
            .AnyAsync(l => l.MaDot == dot.Id && l.Loai == request.Loai && l.MaGiangVien == null, cancellationToken);

        if (daCo)
            throw AppException.Conflict($"Đợt này đã có lịch loại {request.Loai}.");

        var maBieuMau = await KiemTraBieuMauAsync(request.MaBieuMau, cancellationToken);

        var lich = new LichBaoCao
        {
            MaDot = dot.Id,
            Loai = request.Loai,
            TieuDe = request.TieuDe.Trim(),
            MoTa = request.MoTa?.Trim(),
            FileMauUrl = request.FileMauUrl?.Trim(),
            MaBieuMau = maBieuMau,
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

        await ThongBaoLichAsync(lich, $"Lịch nộp mới: {lich.TieuDe}", daDoiHan: false, cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task<LichBaoCaoResponse> SuaAsync(string maLich, SuaLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenMocChung();

        var lich = await _db.LichBaoCaos
            .FirstOrDefaultAsync(l => l.Id == maLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch đã khóa, không thể sửa. Hãy mở khóa trước.");

        if (lich.Loai != request.Loai)
        {
            var daCo = await _db.LichBaoCaos.IgnoreQueryFilters()
                .AnyAsync(l => l.Id != lich.Id && l.MaDot == lich.MaDot && l.Loai == request.Loai
                               && l.MaGiangVien == lich.MaGiangVien, cancellationToken);

            if (daCo)
                throw AppException.Conflict($"Đợt này đã có lịch loại {request.Loai}.");
        }

        var maBieuMau = await KiemTraBieuMauAsync(request.MaBieuMau, cancellationToken);

        var truoc = new { lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc };

        lich.Loai = request.Loai;
        lich.TieuDe = request.TieuDe.Trim();
        lich.MoTa = request.MoTa?.Trim();
        lich.FileMauUrl = request.FileMauUrl?.Trim();
        lich.MaBieuMau = maBieuMau;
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

        if (truoc.HanNop != lich.HanNop || truoc.TieuDe != lich.TieuDe)
            await ThongBaoLichAsync(lich, $"Lịch nộp đã đổi: {lich.TieuDe}", daDoiHan: truoc.HanNop != lich.HanNop, cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task<LichBaoCaoResponse> DoiKhoaAsync(string maLich, DoiKhoaLichBaoCaoRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenMocChung();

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
        YeuCauQuyenMocChung();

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

    public async Task<LichBaoCaoResponse> TaoCaNhanAsync(
        TaoLichCaNhanRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Chỉ giảng viên hướng dẫn được tạo lịch riêng cho nhóm của mình.");

        // MaGiangVien lấy từ hồ sơ GV đăng nhập — tuyệt đối không nhận từ client.
        var maGiangVien = await LayMaGiangVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ giảng viên của bạn.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể tạo lịch nộp riêng.");

        // Lịch riêng không được muộn hơn mốc chung cùng loại trong đợt.
        var mocChung = await _db.LichBaoCaos.AsNoTracking()
            .FirstOrDefaultAsync(l => l.MaDot == dot.Id && l.Loai == request.Loai && l.MaGiangVien == null,
                cancellationToken);
        if (mocChung is not null && request.HanNop > mocChung.HanNop)
        {
            throw new AppException(
                "Lịch riêng không được muộn hơn mốc chung của đợt.",
                422,
                new Dictionary<string, string[]>
                {
                    ["hanNop"] = new[] { $"Mốc chung loại {request.Loai} chốt lúc {mocChung.HanNop:dd/MM/yyyy HH:mm} — lịch riêng phải sớm hơn hoặc bằng." }
                });
        }

        var daCoRieng = await _db.LichBaoCaos.IgnoreQueryFilters()
            .AnyAsync(l => l.MaDot == dot.Id && l.Loai == request.Loai && l.MaGiangVien == maGiangVien,
                cancellationToken);
        if (daCoRieng)
            throw AppException.Conflict($"Bạn đã có lịch riêng loại {request.Loai} trong đợt này.");

        var maBieuMau = await KiemTraBieuMauAsync(request.MaBieuMau, cancellationToken);

        var lich = new LichBaoCao
        {
            MaDot = dot.Id,
            MaGiangVien = maGiangVien,
            Loai = request.Loai,
            TieuDe = request.TieuDe.Trim(),
            MoTa = request.MoTa?.Trim(),
            FileMauUrl = request.FileMauUrl?.Trim(),
            MaBieuMau = maBieuMau,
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
            moTa: $"GVHD tạo lịch riêng {lich.TieuDe}",
            giaTriMoi: new
            {
                lich.MaDot,
                lich.Loai,
                lich.TieuDe,
                lich.HanNop,
                lich.MaGiangVien,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoLichAsync(lich, $"Lịch nộp mới: {lich.TieuDe}", daDoiHan: false, cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    /// <summary>Nạp lịch RIÊNG của GV đang đăng nhập; không phải của mình/không tồn tại → 404 (ẩn tồn tại).</summary>
    private async Task<LichBaoCao> LayLichRiengCuaToiAsync(string maLich, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Chỉ giảng viên hướng dẫn quản lý được lịch riêng của mình.");

        var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        return await _db.LichBaoCaos
                   .FirstOrDefaultAsync(l => l.Id == maLich && l.MaGiangVien == maGv, cancellationToken)
               ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");
    }

    private async Task KiemTraKhongMuonHonMocChungAsync(
        string maDot, string loai, DateTime hanNop, CancellationToken cancellationToken)
    {
        var mocChung = await _db.LichBaoCaos.AsNoTracking()
            .FirstOrDefaultAsync(l => l.MaDot == maDot && l.Loai == loai && l.MaGiangVien == null,
                cancellationToken);
        if (mocChung is not null && hanNop > mocChung.HanNop)
        {
            throw new AppException(
                "Lịch riêng không được muộn hơn mốc chung của đợt.",
                422,
                new Dictionary<string, string[]>
                {
                    ["hanNop"] = new[] { $"Mốc chung loại {loai} chốt lúc {mocChung.HanNop:dd/MM/yyyy HH:mm} — lịch riêng phải sớm hơn hoặc bằng." }
                });
        }
    }

    public async Task<LichBaoCaoResponse> SuaCaNhanAsync(
        string maLich,
        SuaLichBaoCaoRequest request,
        CancellationToken cancellationToken = default)
    {
        var lich = await LayLichRiengCuaToiAsync(maLich, cancellationToken);

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch đã khóa, không thể sửa. Hãy mở khóa trước.");

        if (lich.Loai != request.Loai)
        {
            var daCo = await _db.LichBaoCaos.IgnoreQueryFilters()
                .AnyAsync(l => l.Id != lich.Id && l.MaDot == lich.MaDot && l.Loai == request.Loai
                               && l.MaGiangVien == lich.MaGiangVien, cancellationToken);
            if (daCo)
                throw AppException.Conflict($"Bạn đã có lịch riêng loại {request.Loai} trong đợt này.");
        }

        await KiemTraKhongMuonHonMocChungAsync(lich.MaDot, request.Loai, request.HanNop, cancellationToken);

        var maBieuMau = await KiemTraBieuMauAsync(request.MaBieuMau, cancellationToken);

        var truoc = new { lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc };
        lich.Loai = request.Loai;
        lich.TieuDe = request.TieuDe.Trim();
        lich.MoTa = request.MoTa?.Trim();
        lich.FileMauUrl = request.FileMauUrl?.Trim();
        lich.MaBieuMau = maBieuMau;
        lich.NgayBatDauNop = request.NgayBatDauNop;
        lich.HanNop = request.HanNop;
        lich.BatBuoc = request.BatBuoc;
        lich.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.LichBaoCao, lich.Id,
            moTa: "GVHD cập nhật lịch riêng",
            giaTriCu: truoc,
            giaTriMoi: new { lich.Loai, lich.TieuDe, lich.HanNop, lich.BatBuoc },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        if (truoc.HanNop != lich.HanNop || truoc.TieuDe != lich.TieuDe)
            await ThongBaoLichAsync(lich, $"Lịch nộp đã đổi: {lich.TieuDe}", daDoiHan: truoc.HanNop != lich.HanNop, cancellationToken);

        return await ChiTietAsync(lich.Id, cancellationToken);
    }

    public async Task XoaCaNhanAsync(string maLich, CancellationToken cancellationToken = default)
    {
        var lich = await LayLichRiengCuaToiAsync(maLich, cancellationToken);

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch đã khóa, không thể xoá.");

        var soBaiNop = await _db.BaiNops.CountAsync(b => b.MaLich == lich.Id, cancellationToken);
        if (soBaiNop > 0)
            throw AppException.Conflict($"Lịch đã có {soBaiNop} bài nộp, không thể xoá.");

        lich.DaXoa = true;
        lich.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.LichBaoCao, lich.Id,
            moTa: "GVHD xoá mềm lịch riêng",
            giaTriCu: new { lich.MaDot, lich.Loai, lich.TieuDe },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    /// <summary>Thông báo (in-app + email) cho SV đang thực tập trong đợt và GVHD liên quan khi tạo/đổi lịch nộp.</summary>
    private async Task ThongBaoLichAsync(LichBaoCao lich, string tieuDe, bool daDoiHan, CancellationToken cancellationToken)
    {
        if (_notifier is null) return;

        var phien = _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == lich.MaDot && p.TrangThai == TrangThaiPhienOjt.DangThucTap);
        if (lich.MaGiangVien is not null)
            phien = phien.Where(p => p.MaGiangVien == lich.MaGiangVien);

        var maSinhViens = phien.Select(p => p.MaSinhVien);
        var nguoiDungSv = await _db.SinhViens.AsNoTracking()
            .Where(s => maSinhViens.Contains(s.Id))
            .Select(s => s.MaNguoiDung)
            .Distinct()
            .ToListAsync(cancellationToken);

        List<string> nguoiDungGv;
        if (lich.MaGiangVien is not null)
        {
            nguoiDungGv = await _db.GiangViens.AsNoTracking()
                .Where(g => g.Id == lich.MaGiangVien)
                .Select(g => g.MaNguoiDung)
                .ToListAsync(cancellationToken);
        }
        else
        {
            var maGvs = phien.Select(p => p.MaGiangVien).Distinct();
            nguoiDungGv = await _db.GiangViens.AsNoTracking()
                .Where(g => maGvs.Contains(g.Id))
                .Select(g => g.MaNguoiDung)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var nguoiNhan = nguoiDungSv.Concat(nguoiDungGv)
            .Where(id => !string.IsNullOrWhiteSpace(id) && id != _currentUser.MaNguoiDung)
            .Distinct()
            .ToList();
        if (nguoiNhan.Count == 0) return;

        var tenBieuMau = lich.MaBieuMau is null
            ? null
            : await _db.BieuMaus.AsNoTracking()
                .Where(b => b.Id == lich.MaBieuMau)
                .Select(b => b.TenBieuMau)
                .FirstOrDefaultAsync(cancellationToken);

        var hanNopVn = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(lich.HanNop, DateTimeKind.Utc), TimMuiGioVietNam());
        var noiDung =
            $"Lịch \"{lich.TieuDe}\" {(daDoiHan ? "đã được cập nhật, hạn nộp mới" : "hạn nộp")} lúc {hanNopVn:dd/MM/yyyy HH:mm}. " +
            "Vui lòng xem chi tiết và nộp bài đúng hạn trong mục Lịch báo cáo." +
            (tenBieuMau is null ? "" : $" Biểu mẫu đính kèm: {tenBieuMau}.");

        await _notifier.GuiNhieuAsync(
            nguoiNhan, LoaiSuKienThongBao.LichBaoCao, tieuDe, noiDung,
            $"/lich-bao-cao?maDot={lich.MaDot}&maLich={lich.Id}", guiMail: true, cancellationToken);
    }

    private static TimeZoneInfo TimMuiGioVietNam()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Utc;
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
        MaGiangVien = l.MaGiangVien,
        TenGiangVien = l.GiangVien?.NguoiDung?.HoTen,
        MaBieuMau = l.MaBieuMau,
        TenBieuMau = l.BieuMau?.TenBieuMau,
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
