using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Storage;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>Danh mục biểu mẫu: đọc mọi vai trò đăng nhập; tạo/sửa/xoá chỉ GiáoVu/Admin (gồm kiêm nhiệm).</summary>
public class BieuMauService : IBieuMauService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IFileStorage? _storage;

    public BieuMauService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IFileStorage? storage = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _storage = storage;
    }

    private string? VaiTroQuanLy => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.GiaoVu or VaiTro.TrungBoMon or VaiTro.Admin);

    private void YeuCauQuyenQuanLy()
    {
        if (VaiTroQuanLy is null)
            throw AppException.Forbidden("Chỉ Giáo vụ, Trưởng bộ môn hoặc Admin được quản lý danh mục biểu mẫu.");
    }

    private static string? ChuanHoa(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();

    public async Task<List<BieuMauResponse>> DanhSachAsync(string? maDot = null, CancellationToken cancellationToken = default)
    {
        var q = _db.BieuMaus.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(maDot))
        {
            var dot = maDot.Trim();
            // Mẫu chuẩn dùng chung + bản riêng của đợt được chọn.
            q = q.Where(b => b.MaDot == null || b.MaDot == dot);
        }

        // Chỉ chiếu cột nhẹ (không tải bytea) — CoFile suy từ cột du_lieu có dữ liệu hay không.
        var items = await q
            .OrderBy(b => b.ThuTu)
            .ThenBy(b => b.TenBieuMau)
            .Select(b => new BieuMauResponse
            {
                MaBieuMau = b.Id,
                TenBieuMau = b.TenBieuMau,
                Loai = b.Loai,
                FileUrl = b.FileUrl,
                GhiChu = b.GhiChu,
                ThuTu = b.ThuTu,
                MaDot = b.MaDot,
                MaMuc = b.MaMuc,
                TenFile = b.TenFile,
                ContentType = b.ContentType,
                KichThuoc = b.KichThuoc,
                CoFile = b.DuLieu != null || b.FileKey != null,
                NgayTao = b.NgayTao
            })
            .ToListAsync(cancellationToken);

        var cacMaMuc = items.Where(b => b.MaMuc is not null).Select(b => b.MaMuc!).Distinct().ToList();
        if (cacMaMuc.Count > 0)
        {
            var tenMucTheoMa = await _db.MucBieuMaus.AsNoTracking()
                .Where(m => cacMaMuc.Contains(m.Id))
                .Select(m => new { m.Id, m.TenMuc })
                .ToDictionaryAsync(m => m.Id, m => m.TenMuc, cancellationToken);
            foreach (var item in items)
            {
                if (item.MaMuc is not null && tenMucTheoMa.TryGetValue(item.MaMuc, out var tenMuc))
                    item.TenMuc = tenMuc;
            }
        }

        return items;
    }

    private async Task<string?> KiemTraMaMucAsync(string? maMuc, CancellationToken cancellationToken)
    {
        var muc = ChuanHoa(maMuc);
        if (muc is null) return null;
        var coTonTai = await _db.MucBieuMaus.AsNoTracking().AnyAsync(m => m.Id == muc, cancellationToken);
        if (!coTonTai)
            throw AppException.NotFound("Không tìm thấy mục biểu mẫu.");
        return muc;
    }

    private async Task<string?> LayTenMucAsync(string? maMuc, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maMuc)) return null;
        return await _db.MucBieuMaus.AsNoTracking()
            .Where(m => m.Id == maMuc)
            .Select(m => m.TenMuc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<string?> KiemTraMaDotAsync(string? maDot, CancellationToken cancellationToken)
    {
        var dot = ChuanHoa(maDot);
        if (dot is null) return null;
        var coTonTai = await _db.DotOjts.AsNoTracking().AnyAsync(d => d.Id == dot, cancellationToken);
        if (!coTonTai)
            throw AppException.NotFound("Không tìm thấy đợt thực tập.");
        return dot;
    }

    public async Task<BieuMauResponse> TaoAsync(TaoBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = new BieuMau
        {
            TenBieuMau = request.TenBieuMau.Trim(),
            Loai = request.Loai.Trim(),
            FileUrl = ChuanHoa(request.FileUrl),
            GhiChu = ChuanHoa(request.GhiChu),
            ThuTu = request.ThuTu,
            MaDot = await KiemTraMaDotAsync(request.MaDot, cancellationToken),
            MaMuc = await KiemTraMaMucAsync(request.MaMuc, cancellationToken)
        };

        _db.BieuMaus.Add(bieuMau);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.BieuMau, bieuMau.Id,
            moTa: $"Thêm biểu mẫu {bieuMau.TenBieuMau}",
            giaTriMoi: new
            {
                bieuMau.TenBieuMau,
                bieuMau.Loai,
                bieuMau.FileUrl,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(bieuMau, await LayTenMucAsync(bieuMau.MaMuc, cancellationToken));
    }

    public async Task<BieuMauResponse> SuaAsync(string maBieuMau, SuaBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = await _db.BieuMaus
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        var truoc = new { bieuMau.TenBieuMau, bieuMau.Loai, bieuMau.FileUrl, bieuMau.ThuTu };

        bieuMau.TenBieuMau = request.TenBieuMau.Trim();
        bieuMau.Loai = request.Loai.Trim();
        bieuMau.FileUrl = ChuanHoa(request.FileUrl);
        bieuMau.GhiChu = ChuanHoa(request.GhiChu);
        bieuMau.ThuTu = request.ThuTu;
        bieuMau.MaDot = await KiemTraMaDotAsync(request.MaDot, cancellationToken);
        bieuMau.MaMuc = await KiemTraMaMucAsync(request.MaMuc, cancellationToken);
        bieuMau.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BieuMau, bieuMau.Id,
            moTa: "Cập nhật biểu mẫu",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                bieuMau.TenBieuMau,
                bieuMau.Loai,
                bieuMau.FileUrl,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(bieuMau, await LayTenMucAsync(bieuMau.MaMuc, cancellationToken));
    }

    public async Task XoaAsync(string maBieuMau, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = await _db.BieuMaus
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        bieuMau.DaXoa = true;
        bieuMau.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.BieuMau, bieuMau.Id,
            moTa: "Xoá mềm biểu mẫu",
            giaTriCu: new { bieuMau.TenBieuMau, bieuMau.Loai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private const int KichThuocFileToiDa = 5 * 1024 * 1024;

    private static readonly HashSet<string> DuoiFileChoPhep = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".dot", ".dotx", ".xls", ".xlsx"
    };

    private static AppException Loi422File(string noiDung)
        => new(noiDung, 422, new Dictionary<string, string[]> { ["file"] = new[] { noiDung } });

    private static void KiemTraMaSoFile(string tenFile, byte[] duLieu)
    {
        var duoi = Path.GetExtension(tenFile).ToLowerInvariant();
        if (!DuoiFileChoPhep.Contains(duoi))
            throw Loi422File("Chỉ chấp nhận file biểu mẫu .pdf, .doc, .docx, .dot, .xls, .xlsx.");
        if (duLieu.Length == 0)
            throw Loi422File("File tải lên đang trống.");
        if (duLieu.Length > KichThuocFileToiDa)
            throw Loi422File("File biểu mẫu tối đa 5 MB.");

        var hopLe = duoi switch
        {
            ".pdf" => duLieu.Length >= 5 && System.Text.Encoding.ASCII.GetString(duLieu, 0, 5) == "%PDF-",
            ".docx" or ".dotx" or ".xlsx" => duLieu.Length >= 4 && duLieu[0] == 0x50 && duLieu[1] == 0x4B && duLieu[2] == 0x03 && duLieu[3] == 0x04,
            _ => duLieu.Length >= 8 && duLieu[0] == 0xD0 && duLieu[1] == 0xCF && duLieu[2] == 0x11 && duLieu[3] == 0xE0
        };
        if (!hopLe)
            throw Loi422File("Nội dung file không khớp với đuôi file (kiểm tra magic bytes).");
    }

    public async Task<BieuMauResponse> UploadFileAsync(string maBieuMau, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = await _db.BieuMaus
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        var tenChuan = Path.GetFileName((tenFile ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(tenChuan) || tenChuan.Length > 255)
            throw Loi422File("Tên file không hợp lệ.");
        KiemTraMaSoFile(tenChuan, duLieu);

        bieuMau.TenFile = tenChuan;
        bieuMau.ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim()[..Math.Min(100, contentType.Trim().Length)];
        bieuMau.KichThuoc = duLieu.LongLength;
        if (_storage is { DungObjectStorage: true })
        {
            bieuMau.FileKey = await _storage.LuuAsync("bieu-mau", bieuMau.Id, tenChuan, duLieu, bieuMau.ContentType, cancellationToken);
            bieuMau.DuLieu = null;
        }
        else
        {
            bieuMau.FileKey = null;
            bieuMau.DuLieu = duLieu;
        }
        bieuMau.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BieuMau, bieuMau.Id,
            moTa: $"Tải lên file biểu mẫu {tenChuan}",
            giaTriMoi: new { bieuMau.TenBieuMau, bieuMau.TenFile, bieuMau.KichThuoc, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLy },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(bieuMau, await LayTenMucAsync(bieuMau.MaMuc, cancellationToken));
    }

    public async Task<FileBieuMauResult> LayFileAsync(string maBieuMau, CancellationToken cancellationToken = default)
    {
        var bieuMau = await _db.BieuMaus.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        byte[] duLieu;
        if (!string.IsNullOrWhiteSpace(bieuMau.FileKey))
        {
            var tuKho = _storage is { DungObjectStorage: true } ? await _storage.DocAsync(bieuMau.FileKey, cancellationToken) : null;
            duLieu = tuKho ?? throw AppException.NotFound("Không đọc được file biểu mẫu từ kho lưu trữ.");
        }
        else if (bieuMau.DuLieu is { Length: > 0 })
        {
            duLieu = bieuMau.DuLieu;
        }
        else
        {
            throw AppException.NotFound("Biểu mẫu chưa có file tải lên.");
        }

        return new FileBieuMauResult
        {
            DuLieu = duLieu,
            TenFile = string.IsNullOrWhiteSpace(bieuMau.TenFile) ? "bieu-mau" : bieuMau.TenFile,
            ContentType = string.IsNullOrWhiteSpace(bieuMau.ContentType) ? "application/octet-stream" : bieuMau.ContentType
        };
    }

    public async Task<CloneBieuMauChuanResponse> NhanBanChuanChoDotAsync(string maDot, string? loaiMon = null, CancellationToken cancellationToken = default)
    {
        var coQuyen = _currentUser.CacVaiTro.Any(v => v is VaiTro.GiaoVu or VaiTro.TrungBoMon or VaiTro.Admin);
        if (!coQuyen)
            throw AppException.Forbidden("Chỉ Giáo vụ, Trưởng bộ môn hoặc Admin được nhân bản bộ biểu mẫu chuẩn cho đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var mauChuanTatCa = await _db.BieuMaus.AsNoTracking()
            .Where(b => b.MaDot == null)
            .OrderBy(b => b.ThuTu).ThenBy(b => b.TenBieuMau)
            .ToListAsync(cancellationToken);

        // Lọc theo mục: đợt HKDN chỉ nhân mẫu mục HKDN + mẫu dùng chung (không gắn mục/loại).
        var mauChuan = mauChuanTatCa;
        if (!string.IsNullOrWhiteSpace(loaiMon))
        {
            var cacMaMuc = mauChuanTatCa.Where(b => b.MaMuc is not null).Select(b => b.MaMuc!).Distinct().ToList();
            var loaiMonTheoMuc = cacMaMuc.Count == 0
                ? new Dictionary<string, string?>()
                : await _db.MucBieuMaus.AsNoTracking()
                    .Where(m => cacMaMuc.Contains(m.Id))
                    .Select(m => new { m.Id, m.LoaiMon })
                    .ToDictionaryAsync(m => m.Id, m => m.LoaiMon, cancellationToken);
            mauChuan = mauChuanTatCa.Where(b =>
                b.MaMuc is null
                || !loaiMonTheoMuc.TryGetValue(b.MaMuc, out var loaiCuaMuc)
                || string.IsNullOrWhiteSpace(loaiCuaMuc)
                || string.Equals(loaiCuaMuc, loaiMon, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }

        var daCo = await _db.BieuMaus.AsNoTracking()
            .Where(b => b.MaDot == dot.Id)
            .Select(b => new { b.TenBieuMau, b.Loai })
            .ToListAsync(cancellationToken);
        var khoaDaCo = new HashSet<string>(daCo.Select(b => $"{b.TenBieuMau.Trim().ToLowerInvariant()}|{b.Loai}"));

        var daNhanBan = 0;
        var cacBanSao = new List<BieuMau>();
        foreach (var mau in mauChuan)
        {
            var khoa = $"{mau.TenBieuMau.Trim().ToLowerInvariant()}|{mau.Loai}";
            if (!khoaDaCo.Add(khoa)) continue;
            cacBanSao.Add(new BieuMau
            {
                TenBieuMau = mau.TenBieuMau,
                Loai = mau.Loai,
                FileUrl = mau.FileUrl,
                GhiChu = mau.GhiChu,
                ThuTu = mau.ThuTu,
                MaDot = dot.Id,
                MaMuc = mau.MaMuc,
                TenFile = mau.TenFile,
                ContentType = mau.ContentType,
                KichThuoc = mau.KichThuoc,
                FileKey = mau.FileKey,
                DuLieu = mau.DuLieu?.ToArray()
            });
            daNhanBan++;
        }

        if (cacBanSao.Count > 0)
        {
            _db.BieuMaus.AddRange(cacBanSao);
            await _db.SaveChangesAsync(cancellationToken);
            foreach (var banSao in cacBanSao)
            {
                await _audit.GhiAsync(
                    HanhDong.Them, TenBang.BieuMau, banSao.Id,
                    moTa: $"Nhân bản biểu mẫu chuẩn {banSao.TenBieuMau} cho đợt {dot.TenDot}",
                    giaTriMoi: new { banSao.TenBieuMau, banSao.Loai, banSao.MaDot, VaiTroChinh = _currentUser.VaiTro },
                    maNguoiDung: _currentUser.MaNguoiDung,
                    ip: _currentUser.IpAddress,
                    cancellationToken: cancellationToken);
            }
        }

        return new CloneBieuMauChuanResponse
        {
            MaDot = dot.Id,
            DaNhanBan = daNhanBan,
            DaCoSan = mauChuan.Count - daNhanBan
        };
    }

    // -------------------------------------------------------------------
    // Mục biểu mẫu (HKDN / TTTN / TTCM… — tạo thêm mục mới khi có loại đợt mới)
    // -------------------------------------------------------------------
    public async Task<List<MucBieuMauResponse>> DanhSachMucAsync(CancellationToken cancellationToken = default)
    {
        var items = await _db.MucBieuMaus.AsNoTracking()
            .OrderBy(m => m.ThuTu).ThenBy(m => m.TenMuc)
            .ToListAsync(cancellationToken);
        return items.Select(MapMuc).ToList();
    }

    public async Task<MucBieuMauResponse> TaoMucAsync(MucBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var tenMuc = request.TenMuc.Trim();
        var daCo = await _db.MucBieuMaus.AsNoTracking()
            .AnyAsync(m => m.TenMuc.ToLower() == tenMuc.ToLower(), cancellationToken);
        if (daCo)
            throw AppException.Conflict($"Đã có mục biểu mẫu tên \"{tenMuc}\".");

        var muc = new MucBieuMau
        {
            TenMuc = tenMuc,
            LoaiMon = ChuanHoa(request.LoaiMon),
            MoTa = ChuanHoa(request.MoTa),
            ThuTu = request.ThuTu
        };
        _db.MucBieuMaus.Add(muc);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.MucBieuMau, muc.Id,
            moTa: $"Thêm mục biểu mẫu {muc.TenMuc}",
            giaTriMoi: new { muc.TenMuc, muc.LoaiMon, muc.ThuTu, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLy },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return MapMuc(muc);
    }

    public async Task<MucBieuMauResponse> SuaMucAsync(string maMuc, MucBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var muc = await _db.MucBieuMaus
            .FirstOrDefaultAsync(m => m.Id == maMuc, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy mục biểu mẫu.");

        var tenMuc = request.TenMuc.Trim();
        var trungTen = await _db.MucBieuMaus.AsNoTracking()
            .AnyAsync(m => m.Id != muc.Id && m.TenMuc.ToLower() == tenMuc.ToLower(), cancellationToken);
        if (trungTen)
            throw AppException.Conflict($"Đã có mục biểu mẫu tên \"{tenMuc}\".");

        var truoc = new { muc.TenMuc, muc.LoaiMon, muc.ThuTu };
        muc.TenMuc = tenMuc;
        muc.LoaiMon = ChuanHoa(request.LoaiMon);
        muc.MoTa = ChuanHoa(request.MoTa);
        muc.ThuTu = request.ThuTu;
        muc.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.MucBieuMau, muc.Id,
            moTa: "Cập nhật mục biểu mẫu",
            giaTriCu: truoc,
            giaTriMoi: new { muc.TenMuc, muc.LoaiMon, muc.ThuTu, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLy },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return MapMuc(muc);
    }

    public async Task XoaMucAsync(string maMuc, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var muc = await _db.MucBieuMaus
            .FirstOrDefaultAsync(m => m.Id == maMuc, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy mục biểu mẫu.");

        var dangCoBieuMau = await _db.BieuMaus.AsNoTracking()
            .AnyAsync(b => b.MaMuc == muc.Id, cancellationToken);
        if (dangCoBieuMau)
            throw AppException.Conflict($"Mục \"{muc.TenMuc}\" đang có biểu mẫu — hãy chuyển/xóa biểu mẫu trong mục trước.");

        muc.DaXoa = true;
        muc.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.MucBieuMau, muc.Id,
            moTa: "Xoá mềm mục biểu mẫu",
            giaTriCu: new { muc.TenMuc, muc.LoaiMon },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private static MucBieuMauResponse MapMuc(MucBieuMau m) => new()
    {
        MaMuc = m.Id,
        TenMuc = m.TenMuc,
        LoaiMon = m.LoaiMon,
        MoTa = m.MoTa,
        ThuTu = m.ThuTu,
        NgayTao = m.NgayTao
    };

    private static BieuMauResponse Map(BieuMau b, string? tenMuc = null) => new()
    {
        MaBieuMau = b.Id,
        TenBieuMau = b.TenBieuMau,
        Loai = b.Loai,
        FileUrl = b.FileUrl,
        GhiChu = b.GhiChu,
        ThuTu = b.ThuTu,
        MaDot = b.MaDot,
        MaMuc = b.MaMuc,
        TenMuc = tenMuc,
        TenFile = b.TenFile,
        ContentType = b.ContentType,
        KichThuoc = b.KichThuoc,
        CoFile = b.DuLieu is { Length: > 0 } || !string.IsNullOrWhiteSpace(b.FileKey),
        NgayTao = b.NgayTao
    };
}
