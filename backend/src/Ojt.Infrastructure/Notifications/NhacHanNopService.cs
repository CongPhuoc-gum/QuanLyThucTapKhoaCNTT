using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Job nhắc hạn nộp báo cáo: với mọi lịch nộp chưa khóa có hạn trong 3 ngày tới,
/// gửi thông báo (kèm email) cho sinh viên đang thực tập của đợt. Chống nhắc trùng
/// theo (người nhận, loại sự kiện, URL lịch nộp).
/// </summary>
public class NhacHanNopService : INhacHanNopService
{
    private static readonly TimeZoneInfo MuiGioVietNam = TimMuiGioVietNam();

    private readonly IAppDbContext _db;
    private readonly IThongBaoNotifier _notifier;
    private readonly ILogger<NhacHanNopService> _logger;

    public NhacHanNopService(IAppDbContext db, IThongBaoNotifier notifier, ILogger<NhacHanNopService> logger)
    {
        _db = db;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task<NhacHanNopResponse> ChayAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var denHan = now.AddDays(GioiHanP5.SoNgayNhacHanNop);

        var lichSapHetHan = await _db.LichBaoCaos.AsNoTracking()
            .Where(x => !x.DaKhoa && x.HanNop >= now && x.HanNop <= denHan)
            .OrderBy(x => x.HanNop)
            .ToListAsync(cancellationToken);

        var ketQua = new NhacHanNopResponse { SoLichSapHetHan = lichSapHetHan.Count };

        foreach (var lich in lichSapHetHan)
        {
            var maSinhViens = await _db.PhienOjts.AsNoTracking()
                .Where(x => x.MaDot == lich.MaDot && x.TrangThai == TrangThaiPhienOjt.DangThucTap)
                .Select(x => x.MaSinhVien)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (maSinhViens.Count == 0) continue;

            var maNguoiDungs = await _db.SinhViens.AsNoTracking()
                .Where(x => maSinhViens.Contains(x.Id))
                .Select(x => x.MaNguoiDung)
                .Distinct()
                .ToListAsync(cancellationToken);

            var url = $"/lich-bao-cao/{lich.Id}";
            var hanNop = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(lich.HanNop, DateTimeKind.Utc), MuiGioVietNam);

            var tieuDe = $"Sắp đến hạn nộp: {lich.TieuDe}";
            var noiDung =
                $"Lịch \"{lich.TieuDe}\" sẽ hết hạn lúc {hanNop:dd/MM/yyyy HH:mm}. " +
                "Vui lòng nộp bài đúng hạn để không bị đánh dấu nộp muộn.";

            foreach (var maNguoiDung in maNguoiDungs)
            {
                if (await _notifier.DaGuiTruocDoAsync(
                        maNguoiDung, LoaiSuKienThongBao.NhacHanNop, url, cancellationToken))
                {
                    ketQua.SoThongBaoBoQua++;
                    continue;
                }

                var daGui = await _notifier.GuiAsync(
                    maNguoiDung,
                    LoaiSuKienThongBao.NhacHanNop,
                    tieuDe,
                    noiDung,
                    url,
                    guiMail: true,
                    cancellationToken);

                if (daGui is null) ketQua.SoThongBaoBoQua++;
                else ketQua.SoThongBaoDaGui++;
            }
        }

        _logger.LogInformation(
            "[Nhắc hạn nộp] {SoLich} lịch sắp hết hạn, đã gửi {DaGui} thông báo, bỏ qua {BoQua}.",
            ketQua.SoLichSapHetHan, ketQua.SoThongBaoDaGui, ketQua.SoThongBaoBoQua);

        return ketQua;
    }

    private static TimeZoneInfo TimMuiGioVietNam()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }
}
