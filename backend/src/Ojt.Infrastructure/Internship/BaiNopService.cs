using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Storage;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Bài nộp theo lịch: SV nộp nhiều phiên bản, kiểm tra hạn nộp và trạng thái khóa,
/// giảng viên/mentor xem và chấm điểm (P3.5).
/// </summary>
public class BaiNopService : IBaiNopService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IFileStorage? _storage;

    public BaiNopService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IFileStorage? storage = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _storage = storage;
    }

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<BaiNopResponse>> DanhSachAsync(BaiNopQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.BaiNops.AsNoTracking(), cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.MaPhien))
            q = q.Where(b => b.MaPhien == query.MaPhien);

        if (!string.IsNullOrWhiteSpace(query.MaLich))
            q = q.Where(b => b.MaLich == query.MaLich);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiNop))
            q = q.Where(b => b.TrangThaiNop == query.TrangThaiNop);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiDuyet))
            q = q.Where(b => b.TrangThaiDuyet == query.TrangThaiDuyet);

        if (query.LaPhienBanHienTai.HasValue)
            q = q.Where(b => b.LaPhienBanHienTai == query.LaPhienBanHienTai.Value);

        if (query.ChuaCham.HasValue)
            q = query.ChuaCham.Value ? q.Where(b => b.Diem == null) : q.Where(b => b.Diem != null);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(b => b.NgayNop)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BaiNopResponse
            {
                MaBaiNop = b.Id,
                MaPhien = b.MaPhien,
                MaLich = b.MaLich,
                TenLich = b.LichBaoCao != null ? b.LichBaoCao.TieuDe : null,
                LoaiLich = b.LichBaoCao != null ? b.LichBaoCao.Loai : null,
                PhienBan = b.PhienBan,
                LaPhienBanHienTai = b.LaPhienBanHienTai,
                TenGocFile = b.TenGocFile,
                UrlFile = b.UrlFile,
                CoFile = b.DuLieu != null || b.FileKey != null,
                NgayNop = b.NgayNop,
                TrangThaiNop = b.TrangThaiNop,
                TrangThaiDuyet = b.TrangThaiDuyet,
                NguoiDuyet = b.NguoiDuyet,
                NgayDuyet = b.NgayDuyet,
                NhanXet = b.NhanXet,
                Diem = b.Diem,
                NguoiCham = b.NguoiCham,
                NgayCham = b.NgayCham,
                MaSinhVien = b.PhienOjt != null ? b.PhienOjt.MaSinhVien : null,
                MaSoSinhVien = b.PhienOjt != null && b.PhienOjt.SinhVien != null
                    ? b.PhienOjt.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = b.PhienOjt != null && b.PhienOjt.SinhVien != null
                    ? b.PhienOjt.SinhVien.NguoiDung.HoTen : null,
                NgayTao = b.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BaiNopResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<BaiNopResponse> ChiTietAsync(string maBaiNop, CancellationToken cancellationToken = default)
    {
        var baiNop = await _db.BaiNops.AsNoTracking()
            .Include(b => b.LichBaoCao)
            .Include(b => b.PhienOjt).ThenInclude(p => p!.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(b => b.Id == maBaiNop, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        await KiemTraQuyenXemAsync(baiNop, cancellationToken);

        return Map(baiNop);
    }

    // -------------------------------------------------------------------
    // SV nộp / xoá
    // -------------------------------------------------------------------
    public async Task<BaiNopResponse> NopAsync(TaoBaiNopRequest request, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.MaPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        await KiemTraLaSinhVienCuaPhienAsync(phien, cancellationToken);

        if (phien.TrangThai != TrangThaiPhienOjt.DangThucTap)
            throw AppException.Conflict("Phiên thực tập không ở trạng thái đang thực tập.");

        var lich = await _db.LichBaoCaos.AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == request.MaLich, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy lịch nộp báo cáo.");

        if (lich.MaDot != phien.MaDot)
        {
            throw new AppException(
                "Lịch nộp không thuộc đợt của phiên thực tập.",
                422,
                new Dictionary<string, string[]> { ["maLich"] = new[] { "Lịch nộp không thuộc đợt này." } });
        }

        if (lich.DaKhoa)
            throw AppException.Conflict("Lịch nộp đã bị khóa.");

        var homNay = DateOnly.FromDateTime(DateTime.UtcNow);
        if (lich.NgayBatDauNop.HasValue && homNay < lich.NgayBatDauNop.Value)
            throw AppException.Conflict($"Chưa đến thời gian nộp (mở từ {lich.NgayBatDauNop:dd/MM/yyyy}).");

        var now = DateTime.UtcNow;

        // Phiên bản = max (kể cả bản ghi đã xoá mềm) + 1 vì UNIQUE là toàn phần
        var phienBanCu = await _db.BaiNops.IgnoreQueryFilters()
            .Where(b => b.MaPhien == phien.Id && b.MaLich == lich.Id)
            .MaxAsync(b => (int?)b.PhienBan, cancellationToken) ?? 0;

        var phienBan = phienBanCu + 1;

        // Bỏ đánh dấu phiên bản hiện tại của các lần nộp trước
        var dsCu = await _db.BaiNops
            .Where(b => b.MaPhien == phien.Id && b.MaLich == lich.Id && b.LaPhienBanHienTai)
            .ToListAsync(cancellationToken);

        foreach (var cu in dsCu)
        {
            cu.LaPhienBanHienTai = false;
            cu.NgaySua = now;
        }

        var baiNop = new BaiNop
        {
            MaPhien = phien.Id,
            MaLich = lich.Id,
            PhienBan = phienBan,
            LaPhienBanHienTai = true,
            TenGocFile = request.TenGocFile.Trim(),
            UrlFile = string.IsNullOrWhiteSpace(request.UrlFile) ? null : request.UrlFile.Trim(),
            NgayNop = now,
            TrangThaiNop = now > lich.HanNop ? TrangThaiNopBai.Muon : TrangThaiNopBai.DungHan,
            // Không còn bước duyệt: bài nộp được ghi nhận ngay khi SV nộp
            TrangThaiDuyet = TrangThaiDuyetBaiNop.DaDuyet
        };

        _db.BaiNops.Add(baiNop);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            phienBan > 1 ? HanhDong.GhiDe : HanhDong.Them, TenBang.BaiNop, baiNop.Id,
            moTa: phienBan > 1
                ? $"Nộp lại bài (phiên bản {phienBan}) cho lịch {lich.TieuDe}"
                : $"Nộp bài cho lịch {lich.TieuDe}",
            giaTriMoi: new
            {
                baiNop.MaPhien,
                baiNop.MaLich,
                baiNop.PhienBan,
                baiNop.TrangThaiNop,
                baiNop.TenGocFile
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(baiNop.Id, cancellationToken);
    }

    public async Task XoaAsync(string maBaiNop, CancellationToken cancellationToken = default)
    {
        var baiNop = await _db.BaiNops
            .Include(b => b.PhienOjt)
            .FirstOrDefaultAsync(b => b.Id == maBaiNop, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        await KiemTraLaSinhVienCuaPhienAsync(baiNop.PhienOjt!, cancellationToken);

        if (!baiNop.LaPhienBanHienTai)
            throw AppException.Conflict("Chỉ xoá được phiên bản đang có hiệu lực.");

        if (baiNop.Diem.HasValue)
            throw AppException.Conflict("Bài nộp đã được chấm điểm, không thể xoá.");

        baiNop.DaXoa = true;
        baiNop.NgaySua = DateTime.UtcNow;

        // Khôi phục phiên bản trước đó làm bản hiện tại
        var truoc = await _db.BaiNops
            .Where(b => b.MaPhien == baiNop.MaPhien && b.MaLich == baiNop.MaLich && b.Id != baiNop.Id)
            .OrderByDescending(b => b.PhienBan)
            .FirstOrDefaultAsync(cancellationToken);

        if (truoc is not null)
            truoc.LaPhienBanHienTai = true;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.BaiNop, baiNop.Id,
            moTa: $"Xoá mềm bài nộp phiên bản {baiNop.PhienBan}",
            giaTriCu: new { baiNop.MaPhien, baiNop.MaLich, baiNop.PhienBan, baiNop.TenGocFile },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Giảng viên / mentor chấm điểm
    // -------------------------------------------------------------------
    public async Task<BaiNopResponse> ChamAsync(string maBaiNop, ChamBaiNopRequest request, CancellationToken cancellationToken = default)
    {
        var baiNop = await _db.BaiNops
            .Include(b => b.PhienOjt)
            .FirstOrDefaultAsync(b => b.Id == maBaiNop, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        await KiemTraQuyenChamAsync(baiNop.PhienOjt!, cancellationToken);

        var now = DateTime.UtcNow;
        var truoc = baiNop.Diem;

        baiNop.Diem = Math.Round(request.Diem, 2, MidpointRounding.AwayFromZero);
        baiNop.NhanXet = request.NhanXet?.Trim();
        baiNop.NguoiCham = _currentUser.MaNguoiDung;
        baiNop.NgayCham = now;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiNop, baiNop.Id,
            moTa: $"Chấm điểm bài nộp: {baiNop.Diem}",
            giaTriCu: new { Diem = truoc },
            giaTriMoi: new { baiNop.Diem, baiNop.NhanXet, baiNop.NguoiCham },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(baiNop.Id, cancellationToken);
    }

    // -------------------------------------------------------------------
    // File tải lên kèm bài nộp
    // -------------------------------------------------------------------
    private const int KichThuocFileToiDa = 5 * 1024 * 1024;

    private static AppException Loi422File(string noiDung)
        => new(noiDung, 422, new Dictionary<string, string[]> { ["file"] = new[] { noiDung } });

    private static void KiemTraMaSoFile(string tenFile, byte[] duLieu)
    {
        var duoi = Path.GetExtension(tenFile).ToLowerInvariant();
        if (duoi is not (".pdf" or ".doc" or ".docx" or ".png" or ".jpg" or ".jpeg" or ".zip"))
            throw Loi422File("Chỉ chấp nhận file .pdf/.doc/.docx/.png/.jpg/.jpeg/.zip.");
        if (duLieu.Length == 0)
            throw Loi422File("File tải lên đang trống.");
        if (duLieu.Length > KichThuocFileToiDa)
            throw Loi422File("File bài nộp tối đa 5 MB.");

        var hopLe = duoi switch
        {
            ".pdf" => duLieu.Length >= 5 && System.Text.Encoding.ASCII.GetString(duLieu, 0, 5) == "%PDF-",
            ".docx" or ".zip" => duLieu.Length >= 4 && duLieu[0] == 0x50 && duLieu[1] == 0x4B && duLieu[2] == 0x03 && duLieu[3] == 0x04,
            ".png" => duLieu.Length >= 8 && duLieu[0] == 0x89 && duLieu[1] == 0x50 && duLieu[2] == 0x4E && duLieu[3] == 0x47,
            ".jpg" or ".jpeg" => duLieu.Length >= 3 && duLieu[0] == 0xFF && duLieu[1] == 0xD8 && duLieu[2] == 0xFF,
            _ => duLieu.Length >= 8 && duLieu[0] == 0xD0 && duLieu[1] == 0xCF && duLieu[2] == 0x11 && duLieu[3] == 0xE0
        };
        if (!hopLe)
            throw Loi422File("Nội dung file không khớp với đuôi file (kiểm tra magic bytes).");
    }

    public async Task<BaiNopResponse> UploadFileAsync(string maBaiNop, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default)
    {
        var baiNop = await _db.BaiNops
            .Include(b => b.PhienOjt)
            .FirstOrDefaultAsync(b => b.Id == maBaiNop, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        await KiemTraLaSinhVienCuaPhienAsync(baiNop.PhienOjt!, cancellationToken);

        var tenChuan = Path.GetFileName((tenFile ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(tenChuan) || tenChuan.Length > 150)
            throw Loi422File("Tên file không hợp lệ.");
        KiemTraMaSoFile(tenChuan, duLieu);

        baiNop.TenGocFile = tenChuan;
        baiNop.ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim()[..Math.Min(100, contentType.Trim().Length)];
        if (_storage is { DungObjectStorage: true })
        {
            baiNop.FileKey = await _storage.LuuAsync("bai-nop", baiNop.Id, tenChuan, duLieu, baiNop.ContentType, cancellationToken);
            baiNop.DuLieu = null;
        }
        else
        {
            baiNop.FileKey = null;
            baiNop.DuLieu = duLieu;
        }
        baiNop.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiNop, baiNop.Id,
            moTa: $"Tải lên file bài nộp {tenChuan}",
            giaTriMoi: new { baiNop.TenGocFile, KichThuoc = duLieu.LongLength },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(baiNop.Id, cancellationToken);
    }

    public async Task<FileBaiNopResult> LayFileAsync(string maBaiNop, CancellationToken cancellationToken = default)
    {
        var baiNop = await _db.BaiNops.AsNoTracking()
            .Include(b => b.PhienOjt)
            .FirstOrDefaultAsync(b => b.Id == maBaiNop, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        await KiemTraQuyenXemAsync(baiNop, cancellationToken);

        byte[] duLieu;
        if (!string.IsNullOrWhiteSpace(baiNop.FileKey))
        {
            var tuKho = _storage is { DungObjectStorage: true } ? await _storage.DocAsync(baiNop.FileKey, cancellationToken) : null;
            duLieu = tuKho ?? throw AppException.NotFound("Không đọc được file bài nộp từ kho lưu trữ.");
        }
        else if (baiNop.DuLieu is { Length: > 0 })
        {
            duLieu = baiNop.DuLieu;
        }
        else
        {
            throw AppException.NotFound("Bài nộp chưa có file tải lên.");
        }

        return new FileBaiNopResult
        {
            DuLieu = duLieu,
            TenFile = string.IsNullOrWhiteSpace(baiNop.TenGocFile) ? "bai-nop" : baiNop.TenGocFile,
            ContentType = string.IsNullOrWhiteSpace(baiNop.ContentType) ? "application/octet-stream" : baiNop.ContentType
        };
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------
    private async Task<IQueryable<BaiNop>> ApDungDataScopeAsync(IQueryable<BaiNop> q, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
            return maSv is null ? q.Where(_ => false) : q.Where(b => b.PhienOjt!.MaSinhVien == maSv);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken);
            return maGv is null ? q.Where(_ => false) : q.Where(b => b.PhienOjt!.MaGiangVien == maGv);
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null)
                return q.Where(_ => false);

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                return q.Where(b => b.PhienOjt!.MaNhanVien == nhanVien.Id);

            return q.Where(b => b.PhienOjt!.MaDoanhNghiep == nhanVien.MaDoanhNghiep);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(BaiNop baiNop, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return;

        var phien = baiNop.PhienOjt
            ?? throw AppException.NotFound("Không tìm thấy bài nộp.");

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (await LayMaSinhVienCuaToiAsync(cancellationToken) != phien.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy bài nộp.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            if (await LayMaGiangVienCuaToiAsync(cancellationToken) != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy bài nộp.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy bài nộp.");

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo) && phien.MaNhanVien != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy bài nộp.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy bài nộp.");
    }

    private async Task KiemTraQuyenChamAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken);
            if (maGv is not null && maGv == phien.MaGiangVien) return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy bài nộp.");

            if (!VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo))
                throw AppException.Forbidden("Chỉ mentor của doanh nghiệp được chấm điểm bài nộp.");

            if (!string.IsNullOrWhiteSpace(phien.MaNhanVien) && phien.MaNhanVien != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy bài nộp.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy bài nộp.");
    }

    private async Task KiemTraLaSinhVienCuaPhienAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
        if (maSv is null || maSv != phien.MaSinhVien)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    private Task<string?> LayMaSinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(s => (string?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<string?> LayMaGiangVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.GiangViens.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<string?> LayMaDoanhNghiepCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(n => (string?)n.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

    private static BaiNopResponse Map(BaiNop b) => new()
    {
        MaBaiNop = b.Id,
        MaPhien = b.MaPhien,
        MaLich = b.MaLich,
        TenLich = b.LichBaoCao?.TieuDe,
        LoaiLich = b.LichBaoCao?.Loai,
        PhienBan = b.PhienBan,
        LaPhienBanHienTai = b.LaPhienBanHienTai,
        TenGocFile = b.TenGocFile,
        UrlFile = b.UrlFile,
        CoFile = b.DuLieu is { Length: > 0 } || !string.IsNullOrWhiteSpace(b.FileKey),
        NgayNop = b.NgayNop,
        TrangThaiNop = b.TrangThaiNop,
        TrangThaiDuyet = b.TrangThaiDuyet,
        NguoiDuyet = b.NguoiDuyet,
        NgayDuyet = b.NgayDuyet,
        NhanXet = b.NhanXet,
        Diem = b.Diem,
        NguoiCham = b.NguoiCham,
        NgayCham = b.NgayCham,
        MaSinhVien = b.PhienOjt?.MaSinhVien,
        MaSoSinhVien = b.PhienOjt?.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = b.PhienOjt?.SinhVien?.NguoiDung?.HoTen,
        NgayTao = b.NgayTao
    };
}
