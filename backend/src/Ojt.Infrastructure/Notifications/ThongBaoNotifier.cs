using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Tạo thông báo trong bảng thong_bao và gửi email (best-effort).
/// Mọi lỗi đều được nuốt + ghi log để không ảnh hưởng nghiệp vụ chính.
/// </summary>
public class ThongBaoNotifier : IThongBaoNotifier
{
    private readonly IAppDbContext _db;
    private readonly IEmailSender _email;
    private readonly ILogger<ThongBaoNotifier> _logger;
    private readonly string? PublicBaseUrlCuaUngDung;
    private readonly string? KhoaBiMatTheoDoi;

    public ThongBaoNotifier(IAppDbContext db, IEmailSender email, ILogger<ThongBaoNotifier> logger, string? publicBaseUrl = null, string? khoaBiMatTheoDoi = null)
    {
        _db = db;
        _email = email;
        _logger = logger;
        PublicBaseUrlCuaUngDung = publicBaseUrl;
        KhoaBiMatTheoDoi = khoaBiMatTheoDoi;
    }

    public async Task<ThongBaoResponse?> GuiAsync(
        string maNguoiDung,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null)
    {
        try
        {
            var nguoiDung = await _db.NguoiDungs.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == maNguoiDung, cancellationToken);

            if (nguoiDung is null)
            {
                _logger.LogWarning("[Thông báo] Bỏ qua: không tìm thấy người dùng {MaNguoiDung}.", maNguoiDung);
                return null;
            }

            var thongBao = new ThongBao
            {
                MaNguoiDung = maNguoiDung,
                MaNguoiGui = string.IsNullOrWhiteSpace(maNguoiGui) ? null : maNguoiGui.Trim(),
                LoaiSuKien = loaiSuKien,
                TieuDe = CatBatBuoc(tieuDe, 150),
                NoiDung = CatBatBuoc(noiDung, 1000),
                UrlDiDen = Cat(urlDiDen, 255),
                NgayTao = DateTime.UtcNow
            };

            _db.ThongBaos.Add(thongBao);
            await _db.SaveChangesAsync(cancellationToken);

            if (guiMail && !string.IsNullOrWhiteSpace(nguoiDung.Email))
            {
                var tokenTheoDoi = string.IsNullOrWhiteSpace(PublicBaseUrlCuaUngDung) || KhoaBiMatTheoDoi is null
                    ? null
                    : MailTrackingToken.Tao(thongBao.Id, KhoaBiMatTheoDoi, DateTime.UtcNow.AddDays(30));
                var html = MailHtmlBuilder.Dung(
                    thongBao.TieuDe, thongBao.NoiDung, thongBao.UrlDiDen, PublicBaseUrlCuaUngDung, nguoiDung.HoTen, tokenTheoDoi);
                var daGui = await _email.GuiHtmlAsync(nguoiDung.Email, thongBao.TieuDe, thongBao.NoiDung, html, cancellationToken);
                if (daGui)
                {
                    thongBao.DaGuiMail = true;
                    await _db.SaveChangesAsync(cancellationToken);
                }
                else
                {
                    // SMTP lỗi tạm thời: xếp hàng đợi bền vững để job nền gửi lại, không mất mail.
                    await _db.HangDoiMails.AddAsync(new HangDoiMail
                    {
                        MaThongBao = thongBao.Id,
                        DenEmail = nguoiDung.Email,
                        TieuDe = thongBao.TieuDe,
                        NoiDung = thongBao.NoiDung,
                        UrlDiDen = thongBao.UrlDiDen,
                        TenNguoiNhan = nguoiDung.HoTen,
                        TrangThai = TrangThaiHangDoiMail.ChoDuyet,
                        SoLanThu = 1,
                        LanThuTiepTheo = DateTime.UtcNow.AddMinutes(5),
                        LoiCuoi = "Gửi trực tiếp thất bại, chờ job nền gửi lại."
                    }, cancellationToken);
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }

            return ThongBaoMapper.Map(thongBao);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "[Thông báo] Không gửi được thông báo {LoaiSuKien} cho {MaNguoiDung}.",
                loaiSuKien, maNguoiDung);
            return null;
        }
    }

    public async Task<int> GuiNhieuAsync(
        IEnumerable<string> maNguoiDungs,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen = null,
        bool guiMail = true,
        CancellationToken cancellationToken = default,
        string? maNguoiGui = null)
    {
        var soGui = 0;
        foreach (var maNguoiDung in maNguoiDungs.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct())
        {
            var ketQua = await GuiAsync(
                maNguoiDung, loaiSuKien, tieuDe, noiDung, urlDiDen, guiMail, cancellationToken, maNguoiGui);
            if (ketQua is not null) soGui++;
        }

        return soGui;
    }

    public Task<bool> DaGuiTruocDoAsync(
        string maNguoiDung,
        string loaiSuKien,
        string? urlDiDen,
        CancellationToken cancellationToken = default)
        => _db.ThongBaos.AsNoTracking().AnyAsync(
            x => x.MaNguoiDung == maNguoiDung
                 && x.LoaiSuKien == loaiSuKien
                 && x.UrlDiDen == urlDiDen,
            cancellationToken);

    public async Task<bool> GuiLaiMailHangDoiAsync(object hangDoiMailObj, CancellationToken cancellationToken = default)
    {
        if (hangDoiMailObj is not HangDoiMail hang) return false;
        var tokenTheoDoi = string.IsNullOrWhiteSpace(PublicBaseUrlCuaUngDung) || KhoaBiMatTheoDoi is null || string.IsNullOrWhiteSpace(hang.MaThongBao)
            ? null
            : MailTrackingToken.Tao(hang.MaThongBao, KhoaBiMatTheoDoi, DateTime.UtcNow.AddDays(30));
        var html = MailHtmlBuilder.Dung(hang.TieuDe, hang.NoiDung, hang.UrlDiDen, PublicBaseUrlCuaUngDung, hang.TenNguoiNhan, tokenTheoDoi);
        var daGui = await _email.GuiHtmlAsync(hang.DenEmail, hang.TieuDe, hang.NoiDung, html, cancellationToken);
        if (!daGui) return false;

        var tracked = await _db.HangDoiMails.FirstOrDefaultAsync(h => h.Id == hang.Id, cancellationToken);
        if (tracked is not null)
        {
            tracked.TrangThai = TrangThaiHangDoiMail.GuiThanhCong;
            tracked.NgayGuiThanhCong = DateTime.UtcNow;
            tracked.NgaySua = DateTime.UtcNow;
            tracked.LoiCuoi = null;
            await _db.SaveChangesAsync(cancellationToken);
        }
        if (!string.IsNullOrWhiteSpace(hang.MaThongBao))
        {
            var thongBao = await _db.ThongBaos.FirstOrDefaultAsync(x => x.Id == hang.MaThongBao, cancellationToken);
            if (thongBao is not null && !thongBao.DaGuiMail)
            {
                thongBao.DaGuiMail = true;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
        return true;
    }

    /// <summary>Gửi lại email cho một thông báo cụ thể (nút “Gửi lại mail”); chỉ khi thông báo đã có trong DB.</summary>
    public async Task<bool> GuiLaiMailAsync(string maThongBao, CancellationToken cancellationToken = default)
    {
        var thongBao = await _db.ThongBaos.AsNoTracking()
            .Include(x => x.NguoiDung)
            .FirstOrDefaultAsync(x => x.Id == maThongBao, cancellationToken);
        if (thongBao is null || thongBao.NguoiDung is null || string.IsNullOrWhiteSpace(thongBao.NguoiDung.Email))
            return false;

        var tokenTheoDoi = string.IsNullOrWhiteSpace(PublicBaseUrlCuaUngDung) || KhoaBiMatTheoDoi is null
            ? null
            : MailTrackingToken.Tao(thongBao.Id, KhoaBiMatTheoDoi, DateTime.UtcNow.AddDays(30));
        var html = MailHtmlBuilder.Dung(
            thongBao.TieuDe, thongBao.NoiDung, thongBao.UrlDiDen, PublicBaseUrlCuaUngDung, thongBao.NguoiDung.HoTen, tokenTheoDoi);
        var daGui = await _email.GuiHtmlAsync(thongBao.NguoiDung.Email, thongBao.TieuDe, thongBao.NoiDung, html, cancellationToken);
        if (daGui)
        {
            var tracked = await _db.ThongBaos.FirstOrDefaultAsync(x => x.Id == thongBao.Id, cancellationToken);
            if (tracked is not null)
            {
                tracked.DaGuiMail = true;
                await _db.SaveChangesAsync(cancellationToken);
            }
        }
        return daGui;
    }

    public async Task XepHangMailAsync(string? maThongBao, string denEmail, string tieuDe, string noiDung, string? urlDiDen, string? tenNguoiNhan, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(denEmail)) return;
        _db.HangDoiMails.Add(new HangDoiMail
        {
            MaThongBao = maThongBao,
            DenEmail = denEmail.Trim(),
            TieuDe = CatBatBuoc(tieuDe, 150),
            NoiDung = CatBatBuoc(noiDung, 1000),
            UrlDiDen = Cat(urlDiDen, 255),
            TenNguoiNhan = Cat(tenNguoiNhan, 150),
            TrangThai = TrangThaiHangDoiMail.ChoDuyet,
            SoLanThu = 0
        });
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Dọn thông báo đã xóa mềm quá thời hạn lưu giữ (30 ngày) — tránh bảng phình vô hạn.</summary>
    public async Task<int> LapThoiHanLuuTruAsync(CancellationToken cancellationToken = default)
    {
        var moc = DateTime.UtcNow.AddDays(-30);
        var cacId = await _db.ThongBaos.IgnoreQueryFilters()
            .Where(x => x.DaXoa && x.NgayTao <= moc)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);
        if (cacId.Count == 0) return 0;
        var danhSach = await _db.ThongBaos.IgnoreQueryFilters()
            .Where(x => cacId.Contains(x.Id)).ToListAsync(cancellationToken);
        _db.ThongBaos.RemoveRange(danhSach);
        await _db.SaveChangesAsync(cancellationToken);
        return danhSach.Count;
    }

    private static string? Cat(string? value, int max)
        => value is null || value.Length <= max ? value : value[..max];

    private static string CatBatBuoc(string value, int max)
        => value.Length <= max ? value : value[..max];
}

internal static class ThongBaoMapper
{
    public static ThongBaoResponse Map(ThongBao x) => new()
    {
        MaThongBao = x.Id,
        MaNguoiDung = x.MaNguoiDung,
        MaNguoiGui = x.MaNguoiGui,
        HoTenNguoiGui = x.MaNguoiGui is null ? null : x.NguoiGui?.HoTen,
        LoaiSuKien = x.LoaiSuKien,
        TieuDe = x.TieuDe,
        NoiDung = x.NoiDung,
        UrlDiDen = x.UrlDiDen,
        DaDoc = x.DaDoc,
        DaGuiMail = x.DaGuiMail,
        NgayMoMail = x.NgayMoMail,
        NgayClickMail = x.NgayClickMail,
        NgayDoc = x.NgayDoc,
        NgayTao = x.NgayTao
    };
}
