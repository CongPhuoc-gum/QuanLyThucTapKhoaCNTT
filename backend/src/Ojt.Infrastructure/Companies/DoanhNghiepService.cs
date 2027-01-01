using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Application.Notifications;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Notifications;

namespace Ojt.Infrastructure.Companies;

/// <summary>
/// Doanh nghiệp: tra cứu ô chọn + quản lý vòng đời (Đợt 1: ngừng hợp tác, HR tự thêm nhân viên).
/// </summary>
public class DoanhNghiepService : IDoanhNghiepService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IEmailSender _email;
    private readonly IThongBaoNotifier _notifier;
    private readonly IConfiguration _configuration;

    public DoanhNghiepService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IEmailSender email,
        IThongBaoNotifier notifier,
        IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _email = email;
        _notifier = notifier;
        _configuration = configuration;
    }

    private string MatKhauMacDinh => _configuration["Auth:DefaultPassword"] ?? "Abc123456@";

    // Ngừng hợp tác: Trưởng bộ môn/Trưởng khoa (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    private string? VaiTroNgungHopTac => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin);

    public async Task<List<DoanhNghiepLookupResponse>> DanhSachAsync(
        string? tuKhoa,
        CancellationToken cancellationToken = default)
    {
        var q = _db.DoanhNghieps.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim().ToLower();
            q = q.Where(d => d.TenDoanhNghiep.ToLower().Contains(tk)
                             || d.MaSoThue.ToLower().Contains(tk));
        }

        var danhSach = await q
            .OrderBy(d => d.TenDoanhNghiep)
            .ToListAsync(cancellationToken);

        // Thống kê theo DN tính bằng các truy vấn gom nhóm trên bảng liên quan
        // (1 lượt truy vấn mỗi bảng — không N+1 theo từng DN); bản ghi đã xoá mềm bị query filter loại.
        var uyTinTheoDn = new Dictionary<string, (decimal DiemTrungBinh, int SoLuong)>(StringComparer.Ordinal);
        var soPhienTheoDn = new Dictionary<string, int>(StringComparer.Ordinal);
        var soBaiTheoDn = new Dictionary<string, int>(StringComparer.Ordinal);
        var soTaiKhoanTheoDn = new Dictionary<string, int>(StringComparer.Ordinal);
        var kyGanNhatTheoDn = new Dictionary<string, string>(StringComparer.Ordinal);

        if (danhSach.Count > 0)
        {
            var cacMaDn = danhSach.Select(d => d.Id).ToList();

            var cacFeedback = await _db.FeedbackDns.AsNoTracking()
                .Where(f => cacMaDn.Contains(f.MaDoanhNghiep))
                .Select(f => new { f.MaDoanhNghiep, f.DiemHaiLong })
                .ToListAsync(cancellationToken);
            foreach (var nhom in cacFeedback.GroupBy(f => f.MaDoanhNghiep))
            {
                uyTinTheoDn[nhom.Key] = (
                    Math.Round((decimal)nhom.Average(f => f.DiemHaiLong), 2, MidpointRounding.AwayFromZero),
                    nhom.Count());
            }

            // Phiên + bài của DN (chỉ các cột cần cho đếm và kỳ gần nhất).
            var cacPhien = await _db.PhienOjts.AsNoTracking()
                .Where(p => cacMaDn.Contains(p.MaDoanhNghiep))
                .Select(p => new { p.MaDoanhNghiep, p.MaDot, p.NgayTao })
                .ToListAsync(cancellationToken);
            var cacBai = await _db.BaiTuyenDungs.AsNoTracking()
                .Where(b => cacMaDn.Contains(b.MaDoanhNghiep))
                .Select(b => new { b.MaDoanhNghiep, b.MaDot, b.NgayTao })
                .ToListAsync(cancellationToken);

            foreach (var nhom in cacPhien.GroupBy(p => p.MaDoanhNghiep))
                soPhienTheoDn[nhom.Key] = nhom.Count();
            foreach (var nhom in cacBai.GroupBy(b => b.MaDoanhNghiep))
                soBaiTheoDn[nhom.Key] = nhom.Count();

            // Kỳ gần nhất: xét cả phiên và bài, chọn bản ghi có NgayTao lớn nhất theo DN rồi lấy TenDot tương ứng.
            var hoatDongGanNhatTheoDn = cacPhien
                .Select(p => (p.MaDoanhNghiep, p.MaDot, p.NgayTao))
                .Concat(cacBai.Select(b => (b.MaDoanhNghiep, b.MaDot, b.NgayTao)))
                .GroupBy(x => x.MaDoanhNghiep)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.NgayTao).First().MaDot,
                    StringComparer.Ordinal);

            if (hoatDongGanNhatTheoDn.Count > 0)
            {
                var cacMaDotGanNhat = hoatDongGanNhatTheoDn.Values.Distinct().ToList();
                var tenDotTheoMa = await _db.DotOjts.AsNoTracking()
                    .Where(d => cacMaDotGanNhat.Contains(d.Id))
                    .Select(d => new { d.Id, d.TenDot })
                    .ToDictionaryAsync(d => d.Id, d => d.TenDot, StringComparer.Ordinal);
                foreach (var (maDn, maDot) in hoatDongGanNhatTheoDn)
                {
                    if (tenDotTheoMa.TryGetValue(maDot, out var tenDot))
                        kyGanNhatTheoDn[maDn] = tenDot;
                }
            }

            // Tài khoản đăng nhập được: nhân viên DN có nguoi_dung liên kết VÀ có mật khẩu hash
            // (hồ sơ mentor chưa đăng nhập — hash NULL theo pattern import phiên — không tính).
            var cacNhanVien = await _db.NhanVienDns.AsNoTracking()
                .Where(n => cacMaDn.Contains(n.MaDoanhNghiep)
                            && n.MaNguoiDung != null
                            && n.NguoiDung != null
                            && n.NguoiDung.MatKhauHash != null)
                .Select(n => n.MaDoanhNghiep)
                .ToListAsync(cancellationToken);
            foreach (var nhom in cacNhanVien.GroupBy(maDn => maDn))
                soTaiKhoanTheoDn[nhom.Key] = nhom.Count();
        }

        return danhSach.Select(d =>
        {
            var uyTin = uyTinTheoDn.GetValueOrDefault(d.Id);
            return new DoanhNghiepLookupResponse
            {
                MaDoanhNghiep = d.Id,
                TenDoanhNghiep = d.TenDoanhNghiep,
                MaSoThue = d.MaSoThue,
                DiaChiTruSo = d.DiaChiTruSo,
                LoaiDoanhNghiep = d.LoaiDoanhNghiep,
                TrangThai = d.TrangThai,
                DiemUyTin = uyTin.SoLuong > 0 ? uyTin.DiemTrungBinh : null,
                SoFeedback = uyTin.SoLuong,
                SoPhienDaNhan = soPhienTheoDn.GetValueOrDefault(d.Id),
                SoBaiTuyenDung = soBaiTheoDn.GetValueOrDefault(d.Id),
                KyHoatDongGanNhat = kyGanNhatTheoDn.GetValueOrDefault(d.Id),
                SoTaiKhoanDangNhap = soTaiKhoanTheoDn.GetValueOrDefault(d.Id)
            };
        }).ToList();
    }

    public async Task<List<DoanhNghiepDeGuiMailResponse>> DanhSachDeGuiMailAsync(
        CancellationToken cancellationToken = default)
    {
        var coQuyen = _currentUser.CacVaiTro.Any(v =>
            v is VaiTro.LanhDaoKhoa or VaiTro.TrungKhoa or VaiTro.TrungBoMon or VaiTro.Admin);
        if (!coQuyen)
            throw AppException.Forbidden("Chỉ Lãnh đạo khoa, Trưởng khoa, Trưởng bộ môn hoặc Admin được xem danh sách gửi thư hàng loạt.");

        var danhSach = await _db.DoanhNghieps.AsNoTracking()
            .OrderBy(d => d.TenDoanhNghiep)
            .Select(d => new
            {
                d.Id,
                d.TenDoanhNghiep,
                d.MaSoThue,
                d.TrangThai,
                d.EmailLienHe
            })
            .ToListAsync(cancellationToken);
        if (danhSach.Count == 0) return new List<DoanhNghiepDeGuiMailResponse>();

        var cacMaDn = danhSach.Select(d => d.Id).ToList();
        var coDeXuat = await _db.DeXuatDoanhNghieps.AsNoTracking()
            .Where(x => x.MaDoanhNghiep != null && cacMaDn.Contains(x.MaDoanhNghiep)
                        && (!string.IsNullOrWhiteSpace(x.EmailHr)
                            || !string.IsNullOrWhiteSpace(x.EmailMentor)
                            || !string.IsNullOrWhiteSpace(x.HoTenMentor)))
            .Select(x => x.MaDoanhNghiep!)
            .Distinct()
            .ToListAsync(cancellationToken);
        var soTaiKhoan = await _db.NhanVienDns.AsNoTracking()
            .Where(n => cacMaDn.Contains(n.MaDoanhNghiep)
                        && n.MaNguoiDung != null
                        && n.NguoiDung != null
                        && n.NguoiDung.MatKhauHash != null)
            .Select(n => n.MaDoanhNghiep)
            .ToListAsync(cancellationToken);
        var soPhien = await _db.PhienOjts.AsNoTracking()
            .Where(p => cacMaDn.Contains(p.MaDoanhNghiep))
            .Select(p => p.MaDoanhNghiep)
            .ToListAsync(cancellationToken);

        var tapCoDeXuat = new HashSet<string>(coDeXuat, StringComparer.Ordinal);
        return danhSach.Select(d => new DoanhNghiepDeGuiMailResponse
        {
            MaDoanhNghiep = d.Id,
            TenDoanhNghiep = d.TenDoanhNghiep,
            MaSoThue = d.MaSoThue,
            TrangThai = d.TrangThai,
            EmailLienHe = d.EmailLienHe,
            CoDeXuatHrMentor = tapCoDeXuat.Contains(d.Id),
            SoTaiKhoanDangNhap = soTaiKhoan.Count(x => x == d.Id),
            SoPhienDaNhan = soPhien.Count(x => x == d.Id)
        }).ToList();
    }

    public async Task<ThongKeDnTheoDotResponse> ThongKeTheoDotAsync(string maDot, CancellationToken cancellationToken = default)
    {
        var coQuyen = _currentUser.CacVaiTro.Any(v =>
            v is VaiTro.GiaoVu or VaiTro.Admin or VaiTro.TrungBoMon or VaiTro.TrungKhoa or VaiTro.LanhDaoKhoa);
        if (!coQuyen)
            throw AppException.Forbidden("Chỉ giáo vụ, trưởng bộ môn/khoa hoặc Admin được xem thống kê doanh nghiệp theo đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var cacDn = await _db.DoanhNghieps.AsNoTracking()
            .OrderBy(d => d.TenDoanhNghiep)
            .Select(d => new { d.Id, d.TenDoanhNghiep })
            .ToListAsync(cancellationToken);

        var cacBai = await _db.BaiTuyenDungs.AsNoTracking()
            .Where(b => b.MaDot == dot.Id)
            .Select(b => new { b.Id, b.MaDoanhNghiep })
            .ToListAsync(cancellationToken);
        var maCacBai = cacBai.Select(b => b.Id).ToHashSet(StringComparer.Ordinal);
        var soBaiTheoDn = cacBai.GroupBy(b => b.MaDoanhNghiep).ToDictionary(g => g.Key, g => g.Count());

        var soHoSoTheoDn = new Dictionary<string, int>(StringComparer.Ordinal);
        if (maCacBai.Count > 0)
        {
            var cacHoSo = await _db.HoSoUngTuyens.AsNoTracking()
                .Where(h => maCacBai.Contains(h.MaBai))
                .Select(h => new { h.MaBai })
                .ToListAsync(cancellationToken);
            var dnTheoBai = cacBai.ToDictionary(b => b.Id, b => b.MaDoanhNghiep, StringComparer.Ordinal);
            foreach (var hoSo in cacHoSo)
            {
                if (dnTheoBai.TryGetValue(hoSo.MaBai, out var maDn))
                    soHoSoTheoDn[maDn] = soHoSoTheoDn.GetValueOrDefault(maDn) + 1;
            }
        }

        var cacPhien = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == dot.Id)
            .Select(p => new { p.MaDoanhNghiep })
            .ToListAsync(cancellationToken);
        var soPhienTheoDn = cacPhien.GroupBy(p => p.MaDoanhNghiep).ToDictionary(g => g.Key, g => g.Count());

        var cacPhieuDn = await _db.DanhGiaThucTaps.AsNoTracking()
            .Where(dg => dg.TrangThai != TrangThaiDanhGia.ChuaCham
                         && dg.PhienOjt != null && dg.PhienOjt.MaDot == dot.Id)
            .Select(dg => new { dg.PhienOjt!.MaDoanhNghiep, dg.DiemTong })
            .ToListAsync(cancellationToken);
        var phieuTheoDn = cacPhieuDn.GroupBy(d => d.MaDoanhNghiep)
            .ToDictionary(g => g.Key, g => (SoLuong: g.Count(), TongDiem: g.Sum(x => x.DiemTong)));

        var items = cacDn.Select(dn => new ThongKeDnTheoDotItem
        {
            MaDoanhNghiep = dn.Id,
            TenDoanhNghiep = dn.TenDoanhNghiep,
            SoBaiTuyenDung = soBaiTheoDn.GetValueOrDefault(dn.Id),
            SoHoSoUngTuyen = soHoSoTheoDn.GetValueOrDefault(dn.Id),
            SoPhienThucTap = soPhienTheoDn.GetValueOrDefault(dn.Id),
            SoPhieuDnDaCham = phieuTheoDn.TryGetValue(dn.Id, out var phieu) ? phieu.SoLuong : 0,
            DiemTrungBinhDn = phieuTheoDn.TryGetValue(dn.Id, out var phieuTb) && phieuTb.SoLuong > 0
                ? Math.Round(phieuTb.TongDiem / phieuTb.SoLuong, 2, MidpointRounding.AwayFromZero)
                : null
        })
        .OrderByDescending(i => i.SoPhienThucTap)
        .ThenByDescending(i => i.SoHoSoUngTuyen)
        .ThenBy(i => i.TenDoanhNghiep)
        .ToList();

        return new ThongKeDnTheoDotResponse
        {
            MaDot = dot.Id,
            TenDot = dot.TenDot,
            TongSoBaiTuyenDung = cacBai.Count,
            TongSoPhienThucTap = cacPhien.Count,
            DoanhNghieps = items
        };
    }

    public async Task NgungHopTacAsync(string maDoanhNghiep, CancellationToken cancellationToken = default)
    {
        if (VaiTroNgungHopTac is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn, Trưởng khoa hoặc Admin được ngừng hợp tác với doanh nghiệp.");

        var doanhNghiep = await _db.DoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

        if (doanhNghiep.TrangThai == TrangThaiDoanhNghiep.NgungHopTac)
            throw AppException.Conflict("Doanh nghiệp đã ngừng hợp tác.");

        // Chặn khi còn phiên đang thực tập — dữ liệu cũ giữ nguyên, không đụng phiên.
        var soPhienDangChay = await _db.PhienOjts
            .CountAsync(p => p.MaDoanhNghiep == maDoanhNghiep
                             && p.TrangThai == TrangThaiPhienOjt.DangThucTap,
                cancellationToken);
        if (soPhienDangChay > 0)
        {
            throw AppException.Conflict(
                $"Doanh nghiệp còn {soPhienDangChay} phiên đang thực tập. Chỉ ngừng hợp tác khi đã kết thúc/rút hết các phiên này.");
        }

        var truoc = doanhNghiep.TrangThai;

        doanhNghiep.TrangThai = TrangThaiDoanhNghiep.NgungHopTac;
        doanhNghiep.NgayKetThucHopTac = DateOnly.FromDateTime(DateTime.UtcNow);
        doanhNghiep.NgaySua = DateTime.UtcNow;

        // Khóa đăng nhập toàn bộ nhân viên DN theo cùng cơ chế UserService.KhoaAsync.
        var maNguoiDungs = await _db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaDoanhNghiep == maDoanhNghiep && n.MaNguoiDung != null)
            .Select(n => n.MaNguoiDung!)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var soDaKhoa = 0;
        foreach (var maNguoiDung in maNguoiDungs.Distinct())
        {
            var nguoiDung = await _db.NguoiDungs
                .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken);
            if (nguoiDung is null || nguoiDung.TrangThai == TrangThaiNguoiDung.DaKhoa)
                continue;

            nguoiDung.TrangThai = TrangThaiNguoiDung.DaKhoa;
            nguoiDung.NgayKhoa = now;
            nguoiDung.LyDoKhoa = "Doanh nghiệp ngừng hợp tác";
            nguoiDung.MaNguoiKhoa = _currentUser.MaNguoiDung;
            nguoiDung.NgaySua = now;
            soDaKhoa++;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DoanhNghiep, doanhNghiep.Id,
            moTa: "Ngừng hợp tác với doanh nghiệp (khóa tài khoản nhân viên DN)",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new
            {
                doanhNghiep.TrangThai,
                doanhNghiep.NgayKetThucHopTac,
                SoTaiKhoanDaKhoa = soDaKhoa,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroNgungHopTac
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        // Thông báo cho HR/CaHai của DN (mail lỗi không hỏng nghiệp vụ đã lưu ở trên).
        var nhanVienHr = await _db.NhanVienDns
            .Include(n => n.NguoiDung)
            .Where(n => n.MaDoanhNghiep == maDoanhNghiep
                        && n.MaNguoiDung != null
                        && (n.VaiTroNoiBo == VaiTroNoiBo.Hr || n.VaiTroNoiBo == VaiTroNoiBo.CaHai))
            .ToListAsync(cancellationToken);

        var noiDung = $"Doanh nghiệp {doanhNghiep.TenDoanhNghiep} đã ngừng hợp tác với Khoa. "
                      + "Tài khoản nhân viên của doanh nghiệp trên hệ thống OJT đã bị khóa; dữ liệu cũ vẫn được giữ nguyên.";

        foreach (var nhanVien in nhanVienHr)
        {
            var email = nhanVien.NguoiDung?.Email;
            if (!string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    var html = MailHtmlBuilder.Dung(
                        "Thông báo ngừng hợp tác — Hệ thống OJT", noiDung, "/doanh-nghiep",
                        _configuration["Smtp:PublicBaseUrl"], nhanVien.NguoiDung?.HoTen);
                    await _email.GuiHtmlAsync(email, "Thông báo ngừng hợp tác — Hệ thống OJT", noiDung, html, cancellationToken);
                }
                catch
                {
                    // Lỗi mail không được làm hỏng nghiệp vụ chính.
                }
            }
        }

        var maNguoiDungHr = nhanVienHr
            .Select(n => n.MaNguoiDung!)
            .Distinct()
            .ToList();
        if (maNguoiDungHr.Count > 0)
        {
            await _notifier.GuiNhieuAsync(
                maNguoiDungHr,
                LoaiSuKienThongBao.HeThong,
                "Doanh nghiệp đã ngừng hợp tác",
                noiDung,
                $"/doanh-nghiep/{doanhNghiep.Id}",
                guiMail: false,
                cancellationToken);
        }
    }

    public async Task<ThemNhanVienDnResponse> ThemNhanVienAsync(
        string maDoanhNghiep,
        ThemNhanVienDnRequest request,
        CancellationToken cancellationToken = default)
    {
        var doanhNghiep = await _db.DoanhNghieps.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

        // Chỉ HR/CaHai của đúng DN này: DN khác/không gắn DN → 404 (ẩn tồn tại), Mentor thuần → 403.
        var nhanVienCuaToi = await _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);
        if (nhanVienCuaToi is null || nhanVienCuaToi.MaDoanhNghiep != maDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

        if (!VaiTroNoiBo.LaHr(nhanVienCuaToi.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ nhân viên HR của doanh nghiệp được thêm nhân viên mới.");

        var vaiTroNoiBo = string.IsNullOrWhiteSpace(request.VaiTroNoiBo)
            ? VaiTroNoiBo.CaHai
            : request.VaiTroNoiBo.Trim();
        if (!VaiTroNoiBo.HopLe(vaiTroNoiBo))
        {
            throw new AppException(
                "Loại nhân viên doanh nghiệp không hợp lệ.",
                422,
                new Dictionary<string, string[]>
                {
                    ["vaiTroNoiBo"] = new[] { "Loại nhân viên phải là HR, Mentor hoặc CaHai." }
                });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.NguoiDungs.AnyAsync(n => n.Email == email, cancellationToken))
            throw AppException.Conflict($"Email {email} đã thuộc tài khoản khác.");

        var (nguoiDung, nhanVienDn) = NhanVienDnAccountHelper.TaoTaiKhoanNhanVienDn(
            request.HoTen,
            email,
            request.DienThoai,
            vaiTroNoiBo,
            maDoanhNghiep,
            BCrypt.Net.BCrypt.HashPassword(MatKhauMacDinh),
            maGiaoVuCap: null);

        _db.NguoiDungs.Add(nguoiDung);
        _db.NhanVienDns.Add(nhanVienDn);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            foreach (var entry in _db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                entry.State = EntityState.Detached;

            throw AppException.Conflict($"Email {email} đã thuộc tài khoản khác.");
        }

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "HR doanh nghiệp tự thêm nhân viên DN",
            giaTriMoi: new
            {
                nguoiDung.Email,
                nguoiDung.HoTen,
                nguoiDung.VaiTro,
                VaiTroNoiBo = vaiTroNoiBo,
                MaDoanhNghiep = maDoanhNghiep,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        var daGuiMail = await NhanVienDnAccountHelper.GuiMailTaiKhoanAsync(
            _email, email, nguoiDung.HoTen, MatKhauMacDinh, doanhNghiep.TenDoanhNghiep, cancellationToken,
            _configuration["Smtp:PublicBaseUrl"]);

        return new ThemNhanVienDnResponse
        {
            MaNguoiDung = nguoiDung.Id,
            MaNhanVien = nhanVienDn.Id,
            Email = email,
            VaiTroNoiBo = vaiTroNoiBo,
            MatKhauBanDau = MatKhauMacDinh,
            DaGuiMail = daGuiMail
        };
    }
}
