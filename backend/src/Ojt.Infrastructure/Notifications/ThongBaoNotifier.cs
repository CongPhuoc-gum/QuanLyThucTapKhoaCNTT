using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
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

    public ThongBaoNotifier(IAppDbContext db, IEmailSender email, ILogger<ThongBaoNotifier> logger, string? publicBaseUrl = null)
    {
        _db = db;
        _email = email;
        _logger = logger;
        PublicBaseUrlCuaUngDung = publicBaseUrl;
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
                var html = MailHtmlBuilder.Dung(
                    thongBao.TieuDe, thongBao.NoiDung, thongBao.UrlDiDen, PublicBaseUrlCuaUngDung, nguoiDung.HoTen);
                var daGui = await _email.GuiHtmlAsync(nguoiDung.Email, thongBao.TieuDe, thongBao.NoiDung, html, cancellationToken);
                if (daGui)
                {
                    thongBao.DaGuiMail = true;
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
        NgayDoc = x.NgayDoc,
        NgayTao = x.NgayTao
    };
}
