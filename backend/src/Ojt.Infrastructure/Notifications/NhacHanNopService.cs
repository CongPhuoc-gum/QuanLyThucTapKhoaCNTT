using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Job nhắc hạn nộp báo cáo: với mọi lịch nộp chưa khóa có hạn trong 7 ngày tới,
/// gửi thông báo (kèm email) cho sinh viên đang thực tập của đợt — nhắc sớm 7 ngày
/// và nhắc sát hạn 1 ngày. Chống nhắc trùng theo (người nhận, loại sự kiện, URL+mốc nhắc).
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

            var nhacGanNhat = lich.HanNop <= now.AddDays(GioiHanP5.SoNgayNhacHanNopGanNhat);
            var url = $"/lich-bao-cao/{lich.Id}?nhac={(nhacGanNhat ? "gan" : "som")}";
            var hanNop = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(lich.HanNop, DateTimeKind.Utc), MuiGioVietNam);

            var soNgayConLai = Math.Max(1, (int)Math.Ceiling((lich.HanNop - now).TotalDays));
            var tieuDe = nhacGanNhat
                ? $"Sắp đến hạn nộp (còn {soNgayConLai} ngày): {lich.TieuDe}"
                : $"Nhắc hạn nộp (còn khoảng {soNgayConLai} ngày): {lich.TieuDe}";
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

        await NhacHanNopDiemAsync(ketQua, now, denHan, cancellationToken);
        await NhacNhatKyQuaHanChoMentorAsync(ketQua, now, cancellationToken);
        await GuiDigestViecCanXuLyAsync(ketQua, now, cancellationToken);
        await _notifier.LapThoiHanLuuTruAsync(cancellationToken);
        await GuiLaiMailTrongHangDoiAsync(cancellationToken);

        _logger.LogInformation(
            "[Nhắc hạn nộp] {SoLich} lịch sắp hết hạn, đã gửi {DaGui} thông báo, bỏ qua {BoQua}; hạn điểm {SoDot} đợt; mentor nhật ký {SoMentor}; digest {SoDigest}.",
            ketQua.SoLichSapHetHan, ketQua.SoThongBaoDaGui, ketQua.SoThongBaoBoQua,
            ketQua.SoDotSapHetHanNopDiem, ketQua.SoMentorDuocNhacNhatKy, ketQua.SoDigestDaGui);

        return ketQua;
    }

    /// <summary>
    /// Gửi lại các mail trong hàng đợi bền vững: tối đa 50 mail/lượt, giãn cách tăng dần theo số lần thử,
    /// quá 5 lần đánh dấu thất bại (Giáo vụ gửi lại bằng tay). Thành công thì cập nhật cả thông báo nguồn.
    /// </summary>
    private async Task GuiLaiMailTrongHangDoiAsync(CancellationToken cancellationToken)
    {
        try
        {
            var now = DateTime.UtcNow;
            var danhSach = await _db.HangDoiMails.AsNoTracking()
                .Where(h => h.TrangThai == TrangThaiHangDoiMail.ChoDuyet
                            && (h.LanThuTiepTheo == null || h.LanThuTiepTheo <= now))
                .OrderBy(h => h.NgayTao)
                .Take(50)
                .ToListAsync(cancellationToken);
            if (danhSach.Count == 0) return;

            foreach (var hang in danhSach)
            {
                var daGui = await _notifier.GuiLaiMailHangDoiAsync(hang, cancellationToken);
                if (!daGui)
                {
                    hang.SoLanThu++;
                    hang.LoiCuoi = "Gửi từ hàng đợi thất bại (SMTP bận/lỗi tạm thời).";
                    if (hang.SoLanThu >= 5) hang.TrangThai = TrangThaiHangDoiMail.DaThatBai;
                    else hang.LanThuTiepTheo = now.AddMinutes(Math.Pow(2, hang.SoLanThu) * 5);
                    var tracked = await _db.HangDoiMails.FirstOrDefaultAsync(h => h.Id == hang.Id, cancellationToken);
                    if (tracked is not null)
                    {
                        tracked.SoLanThu = hang.SoLanThu;
                        tracked.TrangThai = hang.TrangThai;
                        tracked.LanThuTiepTheo = hang.LanThuTiepTheo;
                        tracked.LoiCuoi = hang.LoiCuoi;
                        tracked.NgaySua = DateTime.UtcNow;
                        await _db.SaveChangesAsync(cancellationToken);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Hàng đợi mail] Lượt gửi lại thất bại toàn cục, sẽ thử lại ở chu kỳ sau.");
        }
    }

    private string NgayVietNam(DateTime utcNow)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), MuiGioVietNam).ToString("yyyyMMdd");

    /// <summary>Nhắc hạn nộp điểm của đợt (7 ngày + sát hạn 1 ngày) cho GVHD và mentor của các phiên đang thực tập.</summary>
    private async Task NhacHanNopDiemAsync(NhacHanNopResponse ketQua, DateTime now, DateTime denHan, CancellationToken cancellationToken)
    {
        var cacDot = await _db.DotOjts.AsNoTracking()
            .Where(d => d.HanNopDiem != null && d.HanNopDiem >= now && d.HanNopDiem <= denHan
                        && d.TrangThai != TrangThaiDotOjt.DaKhoa)
            .OrderBy(d => d.HanNopDiem)
            .ToListAsync(cancellationToken);
        ketQua.SoDotSapHetHanNopDiem = cacDot.Count;

        foreach (var dot in cacDot)
        {
            var hanDiem = dot.HanNopDiem!.Value;
            var cacPhien = await _db.PhienOjts.AsNoTracking()
                .Where(p => p.MaDot == dot.Id && p.TrangThai == TrangThaiPhienOjt.DangThucTap)
                .Select(p => new { p.MaGiangVien, p.MaNhanVien })
                .ToListAsync(cancellationToken);

            var nguoiNhan = new HashSet<string>();
            var maGvs = cacPhien.Select(p => p.MaGiangVien).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            if (maGvs.Count > 0)
            {
                var userGv = await _db.GiangViens.AsNoTracking()
                    .Where(g => maGvs.Contains(g.Id)).Select(g => g.MaNguoiDung).ToListAsync(cancellationToken);
                foreach (var u in userGv) if (!string.IsNullOrWhiteSpace(u)) nguoiNhan.Add(u);
            }
            var maMentors = cacPhien.Select(p => p.MaNhanVien).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            if (maMentors.Count > 0)
            {
                var userMentor = await _db.NhanVienDns.AsNoTracking()
                    .Where(n => maMentors.Contains(n.Id)).Select(n => n.MaNguoiDung).ToListAsync(cancellationToken);
                foreach (var u in userMentor) if (!string.IsNullOrWhiteSpace(u)) nguoiNhan.Add(u);
            }
            if (nguoiNhan.Count == 0) continue;

            var nhacGanNhat = hanDiem <= now.AddDays(GioiHanP5.SoNgayNhacHanNopGanNhat);
            var url = $"/diem-tong-ket?maDot={dot.Id}&nhac={(nhacGanNhat ? "gan" : "som")}";
            var hanVn = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(hanDiem, DateTimeKind.Utc), MuiGioVietNam);
            var soNgayConLai = Math.Max(1, (int)Math.Ceiling((hanDiem - now).TotalDays));
            var tieuDe = nhacGanNhat
                ? $"Sắp hết hạn nộp điểm (còn {soNgayConLai} ngày): {dot.TenDot}"
                : $"Nhắc hạn nộp điểm (còn khoảng {soNgayConLai} ngày): {dot.TenDot}";
            var noiDung =
                $"Đợt \"{dot.TenDot}\" hết hạn nộp điểm lúc {hanVn:dd/MM/yyyy HH:mm}. " +
                "Vui lòng hoàn tất chấm điểm/chốt điểm trước hạn — quá hạn hệ thống sẽ chặn nhập điểm mới.";

            foreach (var maNguoiDung in nguoiNhan)
            {
                if (await _notifier.DaGuiTruocDoAsync(maNguoiDung, LoaiSuKienThongBao.NhacHanNop, url, cancellationToken))
                {
                    ketQua.SoThongBaoBoQua++;
                    continue;
                }
                var daGui = await _notifier.GuiAsync(maNguoiDung, LoaiSuKienThongBao.NhacHanNop, tieuDe, noiDung, url, guiMail: true, cancellationToken);
                if (daGui is null) ketQua.SoThongBaoBoQua++;
                else ketQua.SoThongBaoHanDiemDaGui++;
            }
        }
    }

    /// <summary>Nhắc mentor còn nhật ký chờ duyệt quá 3 ngày (gộp 1 thông báo/mentor/ngày theo URL theo ngày VN).</summary>
    private async Task NhacNhatKyQuaHanChoMentorAsync(NhacHanNopResponse ketQua, DateTime now, CancellationToken cancellationToken)
    {
        var moc = now.AddDays(-3);
        var cacNhatKy = await _db.NhatKyTuans.AsNoTracking()
            .Where(n => n.TrangThaiDuyet == TrangThaiDuyetNhatKy.ChoDuyet
                        && ((n.NgayNop != null && n.NgayNop.Value <= moc) || (n.NgayNop == null && n.NgayTao <= moc)))
            .Select(n => new { n.MaPhien })
            .ToListAsync(cancellationToken);
        if (cacNhatKy.Count == 0) return;

        var cacMaPhien = cacNhatKy.Select(n => n.MaPhien).Distinct().ToList();
        var mentorTheoPhien = await _db.PhienOjts.AsNoTracking()
            .Where(p => cacMaPhien.Contains(p.Id) && p.MaNhanVien != null)
            .Select(p => new { p.Id, p.MaNhanVien })
            .ToDictionaryAsync(p => p.Id, p => p.MaNhanVien!, cancellationToken);

        var demTheoMentor = new Dictionary<string, int>();
        foreach (var nk in cacNhatKy)
        {
            if (mentorTheoPhien.TryGetValue(nk.MaPhien, out var maMentor))
                demTheoMentor[maMentor] = demTheoMentor.GetValueOrDefault(maMentor) + 1;
        }
        if (demTheoMentor.Count == 0) return;

        var urlHomNay = $"/can-xu-ly?nhac=nhatky-{NgayVietNam(now)}";
        foreach (var (maMentor, soLuong) in demTheoMentor)
        {
            var maNguoiDung = await _db.NhanVienDns.AsNoTracking()
                .Where(n => n.Id == maMentor).Select(n => n.MaNguoiDung).FirstOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(maNguoiDung)) continue;
            if (await _notifier.DaGuiTruocDoAsync(maNguoiDung, LoaiSuKienThongBao.NhacHanNop, urlHomNay, cancellationToken))
                continue;

            var daGui = await _notifier.GuiAsync(
                maNguoiDung,
                LoaiSuKienThongBao.NhacHanNop,
                $"Nhắc duyệt nhật ký: còn {soLuong} nhật ký chờ quá 3 ngày",
                $"Bạn đang phụ trách {soLuong} nhật ký tuần chờ duyệt quá 3 ngày. Vui lòng duyệt trong mục Việc cần xử lý để sinh viên không bị chậm tiến độ.",
                urlHomNay,
                guiMail: true,
                cancellationToken);
            if (daGui is not null) ketQua.SoMentorDuocNhacNhatKy++;
        }
    }

    /// <summary>Digest “việc cần xử lý hôm nay” cho GVHD/mentor: tối đa 1 lần/ngày/người, chỉ gửi khi có việc chờ.</summary>
    private async Task GuiDigestViecCanXuLyAsync(NhacHanNopResponse ketQua, DateTime now, CancellationToken cancellationToken)
    {
        var cacPhien = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.TrangThai == TrangThaiPhienOjt.DangThucTap)
            .Select(p => new { p.Id, p.MaGiangVien, p.MaNhanVien })
            .ToListAsync(cancellationToken);
        if (cacPhien.Count == 0) return;

        var demTheoNguoiDung = new Dictionary<string, (int NhatKy, int BaiNop)>();
        // GV chỉ đếm nhật ký đủ điều kiện duyệt thay (>=7 ngày mentor chưa duyệt) — việc GV xử lý được ngay;
        // mentor đếm mọi nhật ký chờ duyệt của phiên mình phụ trách.
        var demChoNhom = async (IEnumerable<string> maPhienNhom, string? maNguoiDung, bool chiQuaHanDuyetThay) =>
        {
            if (string.IsNullOrWhiteSpace(maNguoiDung)) return;
            var dsMaPhien = maPhienNhom.Distinct().ToList();
            if (dsMaPhien.Count == 0) return;
            var mocDuyetThay = now.AddDays(-7);
            var soNhatKy = await _db.NhatKyTuans.AsNoTracking()
                .CountAsync(n => dsMaPhien.Contains(n.MaPhien) && n.TrangThaiDuyet == TrangThaiDuyetNhatKy.ChoDuyet
                                 && (!chiQuaHanDuyetThay
                                     || (n.NgayNop != null && n.NgayNop.Value <= mocDuyetThay)
                                     || (n.NgayNop == null && n.NgayTao <= mocDuyetThay)), cancellationToken);
            var soBaiNop = await _db.BaiNops.AsNoTracking()
                .CountAsync(b => dsMaPhien.Contains(b.MaPhien) && b.LaPhienBanHienTai && b.Diem == null, cancellationToken);
            if (soNhatKy + soBaiNop == 0) return;
            demTheoNguoiDung[maNguoiDung] = (
                demTheoNguoiDung.GetValueOrDefault(maNguoiDung).NhatKy + soNhatKy,
                demTheoNguoiDung.GetValueOrDefault(maNguoiDung).BaiNop + soBaiNop);
        };

        foreach (var nhom in cacPhien.Where(p => !string.IsNullOrWhiteSpace(p.MaGiangVien)).GroupBy(p => p.MaGiangVien!))
        {
            var maNguoiDung = await _db.GiangViens.AsNoTracking()
                .Where(g => g.Id == nhom.Key).Select(g => g.MaNguoiDung).FirstOrDefaultAsync(cancellationToken);
            await demChoNhom(nhom.Select(p => p.Id), maNguoiDung, true);
        }
        foreach (var nhom in cacPhien.Where(p => !string.IsNullOrWhiteSpace(p.MaNhanVien)).GroupBy(p => p.MaNhanVien!))
        {
            var maNguoiDung = await _db.NhanVienDns.AsNoTracking()
                .Where(n => n.Id == nhom.Key).Select(n => n.MaNguoiDung).FirstOrDefaultAsync(cancellationToken);
            await demChoNhom(nhom.Select(p => p.Id), maNguoiDung, false);
        }

        var urlHomNay = $"/can-xu-ly?digest={NgayVietNam(now)}";
        foreach (var (maNguoiDung, dem) in demTheoNguoiDung)
        {
            if (await _notifier.DaGuiTruocDoAsync(maNguoiDung, LoaiSuKienThongBao.NhacHanNop, urlHomNay, cancellationToken))
                continue;
            var daGui = await _notifier.GuiAsync(
                maNguoiDung,
                LoaiSuKienThongBao.NhacHanNop,
                $"Việc cần xử lý hôm nay: {dem.NhatKy} nhật ký chờ duyệt, {dem.BaiNop} bài chưa chấm",
                $"Chào bạn, hiện còn {dem.NhatKy} nhật ký tuần chờ duyệt và {dem.BaiNop} bài nộp chưa chấm điểm thuộc phụ trách của bạn. Xem chi tiết tại mục Việc cần xử lý.",
                urlHomNay,
                guiMail: true,
                cancellationToken);
            if (daGui is not null) ketQua.SoDigestDaGui++;
        }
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
