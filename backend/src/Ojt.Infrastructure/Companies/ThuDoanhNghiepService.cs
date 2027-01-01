using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Companies;

/// <summary>
/// Gửi thư cho doanh nghiệp (2 kênh đã chốt):
/// - HeThong: qua IEmailSender hiện hành (SMTP tắt thì false → ChuaGuiDuocMail, vẫn lưu lịch sử).
/// - MailCaNhan: backend CHỈ ghi lịch sử DaMoSoanMail — frontend mở mailto: để người gửi tự bấm gửi
///   bằng hộp thư trường của mình; HTTP không có cách xác nhận thư đã đi thật ở kênh này.
/// </summary>
public class ThuDoanhNghiepService : IThuDoanhNghiepService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IEmailSender _email;

    public ThuDoanhNghiepService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IEmailSender email)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _email = email;
    }

    // Gửi thư/lấy mẫu: lãnh đạo khoa/trưởng khoa/trưởng bộ môn/Admin (gồm kiêm nhiệm qua CacVaiTro).
    private string? VaiTroGuiThu => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.LanhDaoKhoa or VaiTro.TrungKhoa or VaiTro.TrungBoMon or VaiTro.Admin);

    // Xem lịch sử: nhóm gửi thư + Giáo vụ.
    private bool LaDuocXemLichSu => VaiTroGuiThu is not null || _currentUser.IsInRole(VaiTro.GiaoVu);

    private void YeuCauQuyenGuiThu()
    {
        if (VaiTroGuiThu is null)
            throw AppException.Forbidden("Chỉ Lãnh đạo khoa, Trưởng khoa, Trưởng bộ môn hoặc Admin được gửi thư cho doanh nghiệp.");
    }

    private void YeuCauQuyenXemLichSu()
    {
        if (!LaDuocXemLichSu)
            throw AppException.Forbidden("Bạn không có quyền xem lịch sử thư của doanh nghiệp.");
    }

    private static AppException Loi422(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    private async Task<DoanhNghiep> LayDoanhNghiepAsync(string maDoanhNghiep, CancellationToken cancellationToken)
        => await _db.DoanhNghieps.AsNoTracking()
               .FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
           ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

    /// <summary>Nhãn chức vụ dễ đọc cho snapshot: vai trò chính trước, rồi các vai trò phụ (kiêm nhiệm).</summary>
    private string TaoChucVuSnapshot()
    {
        static string Nhan(string vaiTro) => vaiTro switch
        {
            VaiTro.LanhDaoKhoa => "Lãnh đạo khoa",
            VaiTro.TrungKhoa => "Trưởng khoa",
            VaiTro.TrungBoMon => "Trưởng bộ môn",
            VaiTro.Admin => "Quản trị viên",
            VaiTro.GiaoVu => "Giáo vụ",
            VaiTro.GiangVien => "Giảng viên",
            _ => vaiTro
        };

        var cacVaiTro = new List<string>();
        if (!string.IsNullOrWhiteSpace(_currentUser.VaiTro)) cacVaiTro.Add(_currentUser.VaiTro!);
        foreach (var vt in _currentUser.CacVaiTro)
        {
            if (!cacVaiTro.Contains(vt)) cacVaiTro.Add(vt);
        }

        var chuoi = string.Join(", ", cacVaiTro.Select(Nhan)).Trim();
        return chuoi.Length > 200 ? chuoi[..200] : chuoi;
    }

    private async Task<(string TenNguoiGui, string? ChucVu)> LaySnapshotNguoiGuiAsync(CancellationToken cancellationToken)
    {
        var nguoiDung = await _db.NguoiDungs.AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == _currentUser.MaNguoiDung, cancellationToken);
        var ten = !string.IsNullOrWhiteSpace(nguoiDung?.HoTen)
            ? nguoiDung!.HoTen.Trim()
            : _currentUser.Email ?? _currentUser.MaNguoiDung ?? string.Empty;
        if (ten.Length > 200) ten = ten[..200];
        return (ten, TaoChucVuSnapshot());
    }

    private static string Render(string mau, string tenDoanhNghiep, string tenNguoiGui, string chucVu)
        => mau
            .Replace("{TenDoanhNghiep}", tenDoanhNghiep)
            .Replace("{TenNguoiGui}", tenNguoiGui)
            .Replace("{ChucVuNguoiGui}", chucVu);

    public async Task<MauThuTheoDoanhNghiepResponse> LayMauAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGuiThu();

        var dn = await LayDoanhNghiepAsync(maDoanhNghiep, cancellationToken);
        var (tenNguoiGui, chucVu) = await LaySnapshotNguoiGuiAsync(cancellationToken);
        var chucVuHienThi = chucVu ?? string.Empty;

        var cacMau = new[]
        {
            (MauThuDoanhNghiep.CamOnHopTac, MauThuDoanhNghiep.TieuDeCamOnHopTac, MauThuDoanhNghiep.NoiDungCamOnHopTac),
            (MauThuDoanhNghiep.CamOnTiepNhanSV, MauThuDoanhNghiep.TieuDeCamOnTiepNhanSV, MauThuDoanhNghiep.NoiDungCamOnTiepNhanSV),
            (MauThuDoanhNghiep.ThongBaoChung, MauThuDoanhNghiep.TieuDeThongBaoChung, MauThuDoanhNghiep.NoiDungThongBaoChung)
        };

        return new MauThuTheoDoanhNghiepResponse
        {
            MaDoanhNghiep = dn.Id,
            EmailDich = string.IsNullOrWhiteSpace(dn.EmailLienHe) ? null : dn.EmailLienHe,
            CanhBao = string.IsNullOrWhiteSpace(dn.EmailLienHe)
                ? "Doanh nghiệp chưa có email liên hệ — vui lòng nhập email đích khi gửi."
                : null,
            DanhSachMau = cacMau.Select(m => new MauThuItem
            {
                MaMau = m.Item1,
                TieuDe = Render(m.Item2, dn.TenDoanhNghiep, tenNguoiGui, chucVuHienThi),
                NoiDung = Render(m.Item3, dn.TenDoanhNghiep, tenNguoiGui, chucVuHienThi)
            }).ToList()
        };
    }

    public async Task<GuiThuDoanhNghiepResponse> GuiAsync(
        GuiThuDoanhNghiepRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGuiThu();

        var tieuDe = request.TieuDe?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(tieuDe))
            throw Loi422("Tiêu đề không được để trống.", "tieuDe");
        if (tieuDe.Length > 255)
            throw Loi422("Tiêu đề tối đa 255 ký tự.", "tieuDe");

        var noiDung = request.NoiDung?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(noiDung))
            throw Loi422("Nội dung thư không được để trống.", "noiDung");
        if (noiDung.Length > 4000)
            throw Loi422("Nội dung thư tối đa 4000 ký tự.", "noiDung");

        if (!MauThuDoanhNghiep.HopLe(request.MauThu))
            throw Loi422("Mẫu thư phải là CamOnHopTac, CamOnTiepNhanSV, ThongBaoChung hoặc TuyChinh.", "mauThu");

        var kenh = request.Kenh?.Trim() ?? string.Empty;
        if (!KenhGuiThu.HopLe(kenh))
            throw Loi422("Kênh gửi phải là HeThong hoặc MailCaNhan.", "kenh");

        var dn = await LayDoanhNghiepAsync(request.MaDoanhNghiep, cancellationToken);

        var emailDich = string.IsNullOrWhiteSpace(request.EmailDich)
            ? (string.IsNullOrWhiteSpace(dn.EmailLienHe) ? null : dn.EmailLienHe.Trim().ToLowerInvariant())
            : request.EmailDich.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(emailDich))
        {
            throw Loi422(
                "Doanh nghiệp chưa có email liên hệ — vui lòng nhập email đích.",
                "emailDich");
        }

        if (!Regex.IsMatch(emailDich, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            throw Loi422("Email đích không hợp lệ.", "emailDich");

        string trangThai;
        var daGuiMail = false;
        if (kenh == KenhGuiThu.HeThong)
        {
            try
            {
                daGuiMail = await _email.GuiAsync(emailDich, tieuDe, noiDung, cancellationToken);
            }
            catch
            {
                // SMTP lỗi/không bật: ghi ChuaGuiDuocMail, không ném lỗi nghiệp vụ (pattern hiện hành).
                daGuiMail = false;
            }

            trangThai = daGuiMail ? TrangThaiGuiThu.DaGui : TrangThaiGuiThu.ChuaGuiDuocMail;
        }
        else
        {
            // MailCaNhan: không gọi SMTP — frontend mở mailto: sau khi backend ghi lịch sử này.
            trangThai = TrangThaiGuiThu.DaMoSoanMail;
        }

        var (tenNguoiGui, chucVu) = await LaySnapshotNguoiGuiAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var lichSu = new LichSuThuDn
        {
            MaDoanhNghiep = dn.Id,
            MaNguoiGui = _currentUser.MaNguoiDung ?? string.Empty,
            TenNguoiGui = tenNguoiGui,
            ChucVuNguoiGui = chucVu,
            EmailDich = emailDich,
            TieuDe = tieuDe,
            NoiDung = noiDung,
            Kenh = kenh,
            MauThu = request.MauThu.Trim(),
            TrangThai = trangThai,
            NgayGui = now
        };

        _db.LichSuThuDns.Add(lichSu);
        await _db.SaveChangesAsync(cancellationToken);

        // Audit KHÔNG ghi toàn bộ nội dung thư — chỉ các trường định danh/trạng thái.
        await _audit.GhiAsync(
            HanhDong.Them, TenBang.LichSuThuDn, lichSu.Id,
            moTa: $"Gửi thư cho doanh nghiệp {dn.TenDoanhNghiep} qua kênh {kenh}",
            giaTriMoi: new
            {
                lichSu.MaDoanhNghiep,
                lichSu.Kenh,
                lichSu.TrangThai,
                lichSu.EmailDich,
                lichSu.MauThu,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroGuiThu
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new GuiThuDoanhNghiepResponse
        {
            MaThu = lichSu.Id,
            TrangThai = lichSu.TrangThai,
            Kenh = lichSu.Kenh,
            EmailDich = lichSu.EmailDich,
            DaGuiMail = daGuiMail
        };
    }

    public async Task<List<LichSuThuDnResponse>> LichSuAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenXemLichSu();

        // DN đã xoá mềm/không tồn tại → 404 (query filter); DN mọi trạng thái khác đều xem được lịch sử.
        await LayDoanhNghiepAsync(maDoanhNghiep, cancellationToken);

        var items = await _db.LichSuThuDns.AsNoTracking()
            .Include(t => t.DoanhNghiep)
            .Where(t => t.MaDoanhNghiep == maDoanhNghiep)
            .OrderByDescending(t => t.NgayGui)
            .Take(50)
            .ToListAsync(cancellationToken);

        return items.Select(t => new LichSuThuDnResponse
        {
            MaThu = t.Id,
            MaDoanhNghiep = t.MaDoanhNghiep,
            TenDoanhNghiep = t.DoanhNghiep?.TenDoanhNghiep,
            MaNguoiGui = t.MaNguoiGui,
            TenNguoiGui = t.TenNguoiGui,
            ChucVuNguoiGui = t.ChucVuNguoiGui,
            EmailDich = t.EmailDich,
            TieuDe = t.TieuDe,
            NoiDung = t.NoiDung,
            Kenh = t.Kenh,
            MauThu = t.MauThu,
            TrangThai = t.TrangThai,
            NgayGui = t.NgayGui
        }).ToList();
    }

    /// <summary>
    /// Gửi cùng mẫu thư cho nhiều DN đã tick chọn: mỗi DN tự render tên DN/người gửi riêng,
    /// gọi lại GuiAsync nên vẫn đầy đủ lịch sử + audit. Một DN lỗi không làm hỏng các DN còn lại.
    /// </summary>
    public async Task<GuiHangLoatThuDoanhNghiepResponse> GuiHangLoatAsync(
        GuiHangLoatThuDoanhNghiepRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGuiThu();

        var maDn = (request.MaDoanhNghips ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (maDn.Count == 0)
            throw Loi422("Chọn ít nhất một doanh nghiệp.", "maDoanhNghips");
        if (maDn.Count > 100)
            throw Loi422("Mỗi lần gửi tối đa 100 doanh nghiệp.", "maDoanhNghips");

        var mauThu = request.MauThu?.Trim() ?? string.Empty;
        if (!MauThuDoanhNghiep.HopLe(mauThu))
            throw Loi422("Mẫu thư phải là CamOnHopTac, CamOnTiepNhanSV, ThongBaoChung hoặc TuyChinh.", "mauThu");
        var kenh = string.IsNullOrWhiteSpace(request.Kenh) ? KenhGuiThu.HeThong : request.Kenh.Trim();
        if (!KenhGuiThu.HopLe(kenh))
            throw Loi422("Kênh gửi phải là HeThong hoặc MailCaNhan.", "kenh");

        var danhSachDn = await _db.DoanhNghieps.AsNoTracking()
            .Where(d => maDn.Contains(d.Id))
            .Select(d => new { d.Id, d.TenDoanhNghiep })
            .ToListAsync(cancellationToken);
        var tenDnTheoMa = danhSachDn.ToDictionary(d => d.Id, d => d.TenDoanhNghiep, StringComparer.OrdinalIgnoreCase);

        var ketQua = new GuiHangLoatThuDoanhNghiepResponse { TongSo = maDn.Count };
        foreach (var id in maDn)
        {
            var item = new KetQuaThuHangLoatItem
            {
                MaDoanhNghiep = id,
                TenDoanhNghiep = tenDnTheoMa.TryGetValue(id, out var ten) ? ten : id
            };
            try
            {
                var mauTheoDn = await LayMauAsync(id, cancellationToken);
                item.EmailDich = mauTheoDn.EmailDich;
                var mauChon = mauTheoDn.DanhSachMau.FirstOrDefault(m => m.MaMau == mauThu);
                var tieuDe = string.IsNullOrWhiteSpace(request.TieuDe)
                    ? mauChon?.TieuDe ?? request.TieuDe ?? string.Empty
                    : request.TieuDe.Trim();
                var noiDung = string.IsNullOrWhiteSpace(request.NoiDung)
                    ? mauChon?.NoiDung ?? request.NoiDung ?? string.Empty
                    : request.NoiDung.Trim();

                var gui = await GuiAsync(new GuiThuDoanhNghiepRequest
                {
                    MaDoanhNghiep = id,
                    MauThu = mauThu,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    EmailDich = null,
                    Kenh = kenh
                }, cancellationToken);

                item.ThanhCong = true;
                item.DaGuiMail = gui.DaGuiMail;
                item.TrangThai = gui.TrangThai;
                item.EmailDich = gui.EmailDich;
                ketQua.SoThanhCong++;
                if (gui.DaGuiMail) ketQua.SoDaGuiMail++;
            }
            catch (AppException ex)
            {
                item.ThanhCong = false;
                item.TrangThai = "Loi";
                item.Loi = ex.Message;
                ketQua.SoLoi++;
            }
            ketQua.KetQua.Add(item);
        }
        return ketQua;
    }
}
