using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Notifications;

/// <summary>Nghiệp vụ thông báo trong ứng dụng (P5.1).</summary>
public class ThongBaoService : IThongBaoService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IThongBaoNotifier _notifier;
    private readonly IEmailSender? _email;
    private readonly string? _publicBaseUrl;

    public ThongBaoService(IAppDbContext db, ICurrentUser currentUser, IThongBaoNotifier notifier,
        IEmailSender? email = null, string? publicBaseUrl = null)
    {
        _db = db;
        _currentUser = currentUser;
        _notifier = notifier;
        _email = email;
        _publicBaseUrl = publicBaseUrl;
    }

    private string MaNguoiDungHienTai()
        => _currentUser.MaNguoiDung ?? throw AppException.Unauthorized();

    public async Task<PagedResult<ThongBaoResponse>> DanhSachAsync(
        ThongBaoQuery query,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.ThongBaos.AsNoTracking()
            .Include(x => x.NguoiGui)
            .Where(x => x.MaNguoiDung == maNguoiDung);

        if (query.DaDoc.HasValue)
            q = q.Where(x => x.DaDoc == query.DaDoc.Value);

        if (!string.IsNullOrWhiteSpace(query.LoaiSuKien))
            q = q.Where(x => x.LoaiSuKien == query.LoaiSuKien);

        if (query.TuNgay.HasValue)
            q = q.Where(x => x.NgayTao >= query.TuNgay.Value);

        if (query.DenNgay.HasValue)
            q = q.Where(x => x.NgayTao <= query.DenNgay.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(x => x.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ThongBaoResponse>
        {
            Items = items.Select(ThongBaoMapper.Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ThongBaoResponse> ChiTietAsync(
        string maThongBao,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos.AsNoTracking()
            .Include(x => x.NguoiGui)
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        return ThongBaoMapper.Map(thongBao);
    }

    public async Task<SoChuaDocResponse> DemChuaDocAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var soChuaDoc = await _db.ThongBaos.AsNoTracking()
            .CountAsync(x => x.MaNguoiDung == maNguoiDung && !x.DaDoc, cancellationToken);

        return new SoChuaDocResponse { SoChuaDoc = soChuaDoc };
    }

    public async Task<ThongBaoResponse> DanhDauDaDocAsync(
        string maThongBao,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos.Include(x => x.NguoiGui)
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        if (!thongBao.DaDoc)
        {
            thongBao.DaDoc = true;
            thongBao.NgayDoc = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return ThongBaoMapper.Map(thongBao);
    }

    public async Task<int> DanhDauTatCaDaDocAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var now = DateTime.UtcNow;

        var danhSach = await _db.ThongBaos
            .Where(x => x.MaNguoiDung == maNguoiDung && !x.DaDoc)
            .ToListAsync(cancellationToken);

        foreach (var thongBao in danhSach)
        {
            thongBao.DaDoc = true;
            thongBao.NgayDoc = now;
        }

        if (danhSach.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return danhSach.Count;
    }

    public async Task<GuiThongBaoResponse> GuiAsync(
        GuiThongBaoRequest request,
        CancellationToken cancellationToken = default)
    {
        // Triển khai theo đợt: Trưởng bộ môn/Giảng viên (gồm kiêm nhiệm) gửi cho đúng nhóm thuộc đợt/phiên của mình.
        if (!string.IsNullOrWhiteSpace(request.NhomTrienKhai))
        {
            return await GuiTheoDotAsync(request, cancellationToken);
        }

        // Gửi theo vai trò / người dùng cụ thể là broadcast: chỉ Giáo vụ/Admin/Trưởng bộ môn.
        // Giảng viên hướng dẫn chỉ dùng «Triển khai theo đợt» trong phạm vi phiên mình phụ trách.
        if (!VaiTro.LaQuanLyDaoTao(_currentUser.VaiTro) && !_currentUser.CacVaiTro.Contains(VaiTro.TrungBoMon))
            throw AppException.Forbidden("Chỉ giáo vụ, Trưởng bộ môn hoặc Admin được gửi thông báo theo vai trò/người dùng. Giảng viên dùng Triển khai theo đợt.");

        if (!string.IsNullOrWhiteSpace(request.MaNguoiDung))
        {
            var tonTai = await _db.NguoiDungs.AsNoTracking()
                .AnyAsync(x => x.Id == request.MaNguoiDung, cancellationToken);

            if (!tonTai)
                throw AppException.NotFound("Không tìm thấy người nhận thông báo.");

            var ketQua = await _notifier.GuiAsync(
                request.MaNguoiDung,
                LoaiSuKienThongBao.HeThong,
                request.TieuDe,
                request.NoiDung,
                request.UrlDiDen,
                request.GuiMail,
                cancellationToken);

            if (ketQua is null)
                throw new AppException("Không gửi được thông báo.", 500);

            return new GuiThongBaoResponse
            {
                SoNguoiNhan = 1,
                ThongBaos = new[] { ketQua }
            };
        }

        var maNguoiDungs = await _db.NguoiDungs.AsNoTracking()
            .Where(x => x.VaiTro == request.VaiTro)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (maNguoiDungs.Count == 0)
            throw AppException.NotFound("Không có người dùng nào thuộc vai trò đã chọn.");

        var daGui = await _notifier.GuiNhieuAsync(
            maNguoiDungs,
            LoaiSuKienThongBao.HeThong,
            request.TieuDe,
            request.NoiDung,
            request.UrlDiDen,
            request.GuiMail,
            cancellationToken);

        return new GuiThongBaoResponse
        {
            SoNguoiNhan = daGui,
            ThongBaos = Array.Empty<ThongBaoResponse>()
        };
    }

    /// <summary>
    /// Triển khai theo đợt: Trưởng bộ môn gửi cho GVHD/SV/mentor/DN của đợt;
    /// Giảng viên chỉ gửi cho nhóm SV và mentor thuộc các phiên mình hướng dẫn trong đợt đó.
    /// GiaoVu/Admin giữ toàn quyền như gửi thường.
    /// </summary>
    private async Task<GuiThongBaoResponse> GuiTheoDotAsync(GuiThongBaoRequest request, CancellationToken cancellationToken)
    {
        var nhom = request.NhomTrienKhai!.Trim();
        var cacNhomHopLe = new[] { "SinhVienCuaToi", "GiangVienCuaDot", "MentorCuaDot", "SinhVienCuaDot", "NhanVienDnCuaDot" };
        if (!cacNhomHopLe.Contains(nhom))
            throw new AppException(
                "Nhóm triển khai không hợp lệ.",
                422,
                new Dictionary<string, string[]> { ["nhomTrienKhai"] = new[] { $"Chỉ nhận: {string.Join(", ", cacNhomHopLe)}." } });
        if (string.IsNullOrWhiteSpace(request.MaDot))
            throw new AppException(
                "Chưa chọn đợt triển khai.",
                422,
                new Dictionary<string, string[]> { ["maDot"] = new[] { "Chọn đợt trước khi gửi thông báo theo đợt." } });

        var dotTonTai = await _db.DotOjts.AsNoTracking().AnyAsync(d => d.Id == request.MaDot, cancellationToken);
        if (!dotTonTai) throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var laQuanLyDaoTao = _currentUser.CacVaiTro.Any(v => v is VaiTro.GiaoVu or VaiTro.Admin);
        var laTruongBoMon = _currentUser.CacVaiTro.Contains(VaiTro.TrungBoMon);
        var laGiangVien = _currentUser.CacVaiTro.Contains(VaiTro.GiangVien);
        if (!laQuanLyDaoTao && !laTruongBoMon && !laGiangVien)
            throw AppException.Forbidden("Chỉ giáo vụ, Trưởng bộ môn hoặc giảng viên hướng dẫn được gửi thông báo theo đợt.");

        // GVHD thuần (không kiêm TBM/Giáo vụ/Admin) chỉ thấy phiên mình phụ trách.
        var gvhdThuan = laGiangVien && !laQuanLyDaoTao && !laTruongBoMon;
        var maGvCuaToi = gvhdThuan
            ? await _db.GiangViens.AsNoTracking().IgnoreQueryFilters()
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung).Select(g => (string?)g.Id)
                .FirstOrDefaultAsync(cancellationToken)
            : null;
        IQueryable<PhienOjt> PhienCuaPhamVi()
        {
            var q = _db.PhienOjts.AsNoTracking().IgnoreQueryFilters().Where(p => p.MaDot == request.MaDot);
            return gvhdThuan ? q.Where(p => p.MaGiangVien == maGvCuaToi) : q;
        }

        List<string> nguoiNhan;
        switch (nhom)
        {
            case "SinhVienCuaToi":
            {
                if (!laGiangVien && !laQuanLyDaoTao && !laTruongBoMon)
                    throw AppException.Forbidden("Chỉ giảng viên hướng dẫn mới gửi được cho nhóm sinh viên của mình.");
                var cacMaSv = await PhienCuaPhamVi()
                    .Where(p => p.TrangThai == TrangThaiPhienOjt.DangThucTap)
                    .Select(p => p.MaSinhVien).Distinct().ToListAsync(cancellationToken);
                nguoiNhan = cacMaSv.Count == 0
                    ? new List<string>()
                    : await _db.SinhViens.AsNoTracking().IgnoreQueryFilters()
                        .Where(sv => cacMaSv.Contains(sv.Id) && sv.MaNguoiDung != null)
                        .Select(sv => sv.MaNguoiDung!).Distinct().ToListAsync(cancellationToken);
                break;
            }
            case "GiangVienCuaDot":
            {
                if (!laTruongBoMon && !laQuanLyDaoTao)
                    throw AppException.Forbidden("Chỉ Trưởng bộ môn/Giáo vụ mới gửi được cho giảng viên của đợt.");
                var cacMaGv = await _db.PhienOjts.AsNoTracking().IgnoreQueryFilters()
                    .Where(p => p.MaDot == request.MaDot && p.MaGiangVien != null)
                    .Select(p => p.MaGiangVien!).Distinct().ToListAsync(cancellationToken);
                nguoiNhan = cacMaGv.Count == 0
                    ? new List<string>()
                    : await _db.GiangViens.AsNoTracking().IgnoreQueryFilters()
                        .Where(g => cacMaGv.Contains(g.Id) && g.MaNguoiDung != null)
                        .Select(g => g.MaNguoiDung!).Distinct().ToListAsync(cancellationToken);
                break;
            }
            case "MentorCuaDot":
            {
                var cacMaMentor = await PhienCuaPhamVi()
                    .Where(p => p.MaNhanVien != null)
                    .Select(p => p.MaNhanVien!).Distinct().ToListAsync(cancellationToken);
                nguoiNhan = cacMaMentor.Count == 0
                    ? new List<string>()
                    : await _db.NhanVienDns.AsNoTracking().IgnoreQueryFilters()
                        .Where(n => cacMaMentor.Contains(n.Id) && n.MaNguoiDung != null)
                        .Select(n => n.MaNguoiDung!).Distinct().ToListAsync(cancellationToken);
                break;
            }
            case "NhanVienDnCuaDot":
            {
                var cacDn = await PhienCuaPhamVi()
                    .Select(p => p.MaDoanhNghiep).Distinct().ToListAsync(cancellationToken);
                nguoiNhan = cacDn.Count == 0
                    ? new List<string>()
                    : await _db.NhanVienDns.AsNoTracking().IgnoreQueryFilters()
                        .Where(n => cacDn.Contains(n.MaDoanhNghiep) && n.MaNguoiDung != null)
                        .Select(n => n.MaNguoiDung!).Distinct().ToListAsync(cancellationToken);
                break;
            }
            case "SinhVienCuaDot":
            {
                if (!laTruongBoMon && !laQuanLyDaoTao)
                    throw AppException.Forbidden("Chỉ Trưởng bộ môn/Giáo vụ mới gửi được cho toàn bộ sinh viên của đợt.");
                var cacMaSvToanDot = await _db.PhienOjts.AsNoTracking().IgnoreQueryFilters()
                    .Where(p => p.MaDot == request.MaDot && p.TrangThai == TrangThaiPhienOjt.DangThucTap)
                    .Select(p => p.MaSinhVien).Distinct().ToListAsync(cancellationToken);
                nguoiNhan = cacMaSvToanDot.Count == 0
                    ? new List<string>()
                    : await _db.SinhViens.AsNoTracking().IgnoreQueryFilters()
                        .Where(sv => cacMaSvToanDot.Contains(sv.Id) && sv.MaNguoiDung != null)
                        .Select(sv => sv.MaNguoiDung!).Distinct().ToListAsync(cancellationToken);
                break;
            }
            default:
                nguoiNhan = new List<string>();
                break;
        }

        nguoiNhan = nguoiNhan.Where(x => x != _currentUser.MaNguoiDung).Distinct().ToList();
        if (nguoiNhan.Count == 0)
            throw AppException.NotFound("Nhóm triển khai chưa có người nhận nào trong đợt đã chọn.");

        if (string.IsNullOrWhiteSpace(request.UrlDiDen))
            request.UrlDiDen = nhom is "MentorCuaDot" or "NhanVienDnCuaDot" ? "/ung-tuyen" : "/tong-quan";

        var daGui = await _notifier.GuiNhieuAsync(
            nguoiNhan,
            LoaiSuKienThongBao.HeThong,
            request.TieuDe,
            request.NoiDung,
            request.UrlDiDen,
            request.GuiMail,
            cancellationToken,
            _currentUser.MaNguoiDung);
        return new GuiThongBaoResponse
        {
            SoNguoiNhan = daGui,
            ThongBaos = Array.Empty<ThongBaoResponse>()
        };
    }

    public Task<IReadOnlyList<MauMailResponse>> DanhSachMauMailAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(MauMailCatalog.TatCa);

    /// <summary>
    /// Gửi mail HTML theo mẫu nghiệp vụ từ trang Gửi mail riêng: tới tài khoản hệ thống
    /// (tạo thông báo + gửi mail qua notifier) hoặc tới email trực tiếp (DN ngoài chưa có tài khoản).
    /// Chỉ Giáo vụ / Trưởng bộ môn / Admin (gồm kiêm nhiệm).
    /// </summary>
    public async Task<GuiThongBaoResponse> GuiMailTheoMauAsync(
        GuiMailTheoMauRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.GiaoVu or VaiTro.Admin or VaiTro.TrungBoMon))
            throw AppException.Forbidden("Chỉ giáo vụ, Trưởng bộ môn hoặc Admin được gửi mail từ trang Gửi mail.");

        static AppException Loi422(string noiDung, string truong)
            => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

        var maMau = request.MaMau?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(maMau) || !MauMailCatalog.TatCa.Any(m => string.Equals(m.MaMau, maMau, StringComparison.OrdinalIgnoreCase)))
            throw Loi422("Mẫu mail không hợp lệ. Hãy chọn một mẫu trong danh mục Gửi mail.", "maMau");

        var tieuDe = request.TieuDe?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(tieuDe))
            throw Loi422("Tiêu đề không được để trống.", "tieuDe");
        var noiDung = request.NoiDung?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(noiDung))
            throw Loi422("Nội dung không được để trống.", "noiDung");

        var coNguoiDung = !string.IsNullOrWhiteSpace(request.MaNguoiDung);
        var coEmailTiep = !string.IsNullOrWhiteSpace(request.EmailNhan);
        if (coNguoiDung == coEmailTiep)
            throw Loi422("Hãy chọn đúng một cách nhận: người dùng hệ thống hoặc email trực tiếp.", "maNguoiDung");

        if (coNguoiDung)
        {
            var tonTai = await _db.NguoiDungs.AsNoTracking()
                .AnyAsync(x => x.Id == request.MaNguoiDung, cancellationToken);
            if (!tonTai)
                throw AppException.NotFound("Không tìm thấy người nhận trong hệ thống.");

            var ketQua = await _notifier.GuiAsync(
                request.MaNguoiDung!,
                LoaiSuKienThongBao.HeThong,
                tieuDe,
                noiDung,
                request.UrlDiDen,
                guiMail: true,
                cancellationToken,
                _currentUser.MaNguoiDung);
            if (ketQua is null)
                throw new AppException("Không gửi được mail. Kiểm tra cấu hình SMTP rồi thử lại.", 502);

            return new GuiThongBaoResponse { SoNguoiNhan = 1, ThongBaos = new[] { ketQua } };
        }

        var emailNhan = request.EmailNhan!.Trim().ToLowerInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(emailNhan, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw Loi422("Email nhận không hợp lệ.", "emailNhan");

        var html = MailHtmlBuilder.Dung(tieuDe, noiDung, request.UrlDiDen, _publicBaseUrl, request.TenNguoiNhan);
        var daGui = false;
        if (_email is not null)
        {
            try { daGui = await _email.GuiHtmlAsync(emailNhan, tieuDe, noiDung, html, cancellationToken); }
            catch { daGui = false; }
        }
        if (!daGui)
        {
            // SMTP lỗi tạm thời: xếp hàng đợi bền vững để job nền gửi lại, không mất mail cảm ơn.
            await _notifier.XepHangMailAsync(null, emailNhan, tieuDe, noiDung, request.UrlDiDen, request.TenNguoiNhan, cancellationToken);
        }

        return new GuiThongBaoResponse
        {
            SoNguoiNhan = 1,
            ThongBaos = new[]
            {
                new ThongBaoResponse
                {
                    MaThongBao = string.Empty,
                    MaNguoiDung = string.Empty,
                    LoaiSuKien = LoaiSuKienThongBao.HeThong,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    UrlDiDen = request.UrlDiDen,
                    DaGuiMail = daGui,
                    NgayTao = DateTime.UtcNow
                }
            }
        };
    }

    public async Task GuiLaiMailCuaToiAsync(string maThongBao, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var coTonTai = await _db.ThongBaos.AsNoTracking()
            .AnyAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken);
        if (!coTonTai) throw AppException.NotFound("Không tìm thấy thông báo.");
        var daGui = await _notifier.GuiLaiMailAsync(maThongBao, cancellationToken);
        if (!daGui) throw new AppException("Không gửi lại được email. Kiểm tra cấu hình SMTP rồi thử lại.", 502);
    }

    public async Task<string?> GhiNhanMoMailAsync(string maThongBao, CancellationToken cancellationToken = default)
    {
        var thongBao = await _db.ThongBaos.FirstOrDefaultAsync(x => x.Id == maThongBao, cancellationToken);
        if (thongBao is null) return null;
        if (thongBao.NgayMoMail is null)
        {
            thongBao.NgayMoMail = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
        return thongBao.UrlDiDen;
    }

    public async Task<string?> GhiNhanClickMailAsync(string maThongBao, string? publicBaseUrl, CancellationToken cancellationToken = default)
    {
        var thongBao = await _db.ThongBaos.FirstOrDefaultAsync(x => x.Id == maThongBao, cancellationToken);
        if (thongBao is null) return null;
        if (thongBao.NgayClickMail is null)
        {
            thongBao.NgayClickMail = DateTime.UtcNow;
            thongBao.NgayMoMail ??= DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (string.IsNullOrWhiteSpace(thongBao.UrlDiDen)) return null;
        return MailHtmlBuilder.TaoLinkTuyetDoi(thongBao.UrlDiDen, publicBaseUrl) ?? thongBao.UrlDiDen;
    }

    public async Task XoaAsync(string maThongBao, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        thongBao.DaXoa = true;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
