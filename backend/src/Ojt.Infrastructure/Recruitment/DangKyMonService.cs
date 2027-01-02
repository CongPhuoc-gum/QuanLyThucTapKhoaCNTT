using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Audit;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>
/// Đăng ký học phần theo đợt (P2.7). Giáo vụ import danh sách sinh viên đăng ký
/// Học kỳ doanh nghiệp / Thực tập tốt nghiệp; sinh viên chưa có tài khoản được
/// tạo tự động theo cùng quy tắc với import phiên thực tập.
/// </summary>
public class DangKyMonService : IDangKyMonService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IConfiguration _configuration;
    private readonly IThongBaoNotifier _notifier;

    public DangKyMonService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IConfiguration configuration,
        IThongBaoNotifier notifier)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _configuration = configuration;
        _notifier = notifier;
    }

    public async Task<List<HocPhanResponse>> DanhSachHocPhanAsync(string? loaiMon, CancellationToken cancellationToken = default)
    {
        var q = _db.HocPhans.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(loaiMon))
        {
            if (!LoaiHocPhan.HopLe(loaiMon))
                throw new AppException(
                    "Loại học phần không hợp lệ.",
                    422,
                    new Dictionary<string, string[]> { ["loaiMon"] = new[] { "Chỉ nhận HocKyDoanhNghiep hoặc ThucTapTotNghiep." } });

            q = q.Where(h => h.LoaiMon == loaiMon);
        }

        return await q
            .OrderBy(h => h.LoaiMon)
            .ThenBy(h => h.TenHocPhan)
            .Select(h => new HocPhanResponse
            {
                MaHocPhan = h.Id,
                TenHocPhan = h.TenHocPhan,
                LoaiMon = h.LoaiMon,
                HocKy = h.HocKy,
                NamHoc = h.NamHoc,
                MaQldt = h.MaQldt,
                MaCtdt = h.MaCtdt,
                KhoaApDung = h.KhoaApDung,
                SoTinChi = h.SoTinChi,
                MoTa = h.MoTa,
                NgayHieuLuc = h.NgayHieuLuc,
                SoSinhVienDangKy = _db.DangKyMons.Count(d => d.MaHocPhan == h.Id)
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<DangKyMonResponse>> DanhSachAsync(string maDot, DangKyMonQuery query, CancellationToken cancellationToken = default)
    {
        if (!VaiTro.DuocXemToanBo(_currentUser.CacVaiTro))
            throw AppException.Forbidden("Bạn không có quyền xem danh sách đăng ký môn của đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 50 : Math.Min(query.PageSize, 200);

        var q = _db.DangKyMons.AsNoTracking().Where(d => d.MaDot == maDot);

        if (!string.IsNullOrWhiteSpace(query.MaHocPhan))
            q = q.Where(d => d.MaHocPhan == query.MaHocPhan);

        if (!string.IsNullOrWhiteSpace(query.LoaiMon))
            q = q.Where(d => d.HocPhan != null && d.HocPhan.LoaiMon == query.LoaiMon);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(d => d.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(d => d.SinhVien != null
                             && (d.SinhVien.MaSoSinhVien.ToLower().Contains(tk)
                                 || d.SinhVien.NguoiDung.HoTen.ToLower().Contains(tk)
                                 || (d.SinhVien.Lop != null && d.SinhVien.Lop.ToLower().Contains(tk))));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(d => d.SinhVien!.MaSoSinhVien)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DangKyMonResponse
            {
                MaDangKy = d.Id,
                MaDot = d.MaDot,
                TenDot = dot.TenDot,
                MaSinhVien = d.MaSinhVien,
                MaSoSinhVien = d.SinhVien != null ? d.SinhVien.MaSoSinhVien : string.Empty,
                HoTen = d.SinhVien != null ? d.SinhVien.NguoiDung.HoTen : string.Empty,
                Email = d.SinhVien != null ? d.SinhVien.NguoiDung.Email : null,
                Lop = d.SinhVien != null ? d.SinhVien.Lop : null,
                Khoa = d.SinhVien != null ? d.SinhVien.Khoa : null,
                NganhHoc = d.SinhVien != null ? d.SinhVien.NganhHoc : null,
                HeDaoTao = d.SinhVien != null ? d.SinhVien.HeDaoTao : null,
                MaHocPhan = d.MaHocPhan,
                MaQldt = d.HocPhan != null ? d.HocPhan.MaQldt : null,
                TenHocPhan = d.HocPhan != null ? d.HocPhan.TenHocPhan : string.Empty,
                LoaiMon = d.HocPhan != null ? d.HocPhan.LoaiMon : string.Empty,
                TrangThai = d.TrangThai,
                NgayDangKy = d.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<DangKyMonResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    /// <summary>Chuẩn hoá mã môn QLDT: chỉ giữ chữ số (bỏ tiền tố KD, khoảng trắng, dấu gạch) để so sánh 5505333 = KD5505333.</summary>
    private static string? ChuanHoaMaMonQldt(string? ma)
    {
        if (string.IsNullOrWhiteSpace(ma)) return null;
        var s = new string(ma.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        var so = new string(s.Where(char.IsDigit).ToArray());
        return string.IsNullOrEmpty(so) ? s : so;
    }

    /// <summary>
    /// Import danh sách sinh viên đăng ký một học phần trong đợt. Mỗi dòng độc lập:
    /// dòng lỗi được báo lại, dòng hợp lệ vẫn được ghi; sinh viên chưa có tài khoản
    /// được tạo tự động nếu bật tùy chọn.
    /// </summary>
    public async Task<ImportDangKyMonResponse> ImportAsync(string maDot, ImportDangKyMonRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể import đăng ký môn.");

        var hocPhan = await _db.HocPhans.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.MaHocPhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy học phần.");

        // Đợt đã gắn cố định học phần QLDT → chỉ được import đúng học phần đó.
        static AppException Loi422(string message) => new(message, 422,
            new Dictionary<string, string[]> { ["maHocPhan"] = new[] { message } });
        if (!string.IsNullOrWhiteSpace(dot.MaHocPhan)
            && !string.Equals(dot.MaHocPhan, hocPhan.Id, StringComparison.OrdinalIgnoreCase))
            throw Loi422("Đợt này đã gắn với học phần khác trong Danh mục QLDT — chỉ import đúng học phần của đợt.");

        // Mã môn (Mã QLDT) bắt buộc phải có trong file và khớp học phần của đợt.
        var maQldtCanCo = ChuanHoaMaMonQldt(hocPhan.MaQldt);
        if (string.IsNullOrEmpty(maQldtCanCo))
            throw Loi422($"Học phần \"{hocPhan.TenHocPhan}\" chưa có mã QLDT — hãy đồng bộ Danh mục học phần QLDT trước khi import.");

        var ketQua = new ImportDangKyMonResponse
        {
            MaHocPhan = hocPhan.Id,
            TenHocPhan = hocPhan.TenHocPhan,
            LoaiMon = hocPhan.LoaiMon,
            TongSoDong = request.DanhSach.Count
        };

        // Nạp trước dữ liệu tham chiếu để tránh nhiều truy vấn cho mỗi dòng.
        // Ưu tiên bản ghi đang hoạt động; bản ghi xoá mềm được giữ để báo lỗi rõ ràng.
        var sinhViens = new Dictionary<string, SinhVien>(StringComparer.OrdinalIgnoreCase);
        foreach (var sv in await _db.SinhViens.IgnoreQueryFilters()
                     .Include(s => s.NguoiDung)
                     .OrderBy(s => s.DaXoa)
                     .ToListAsync(cancellationToken))
        {
            sinhViens.TryAdd(sv.MaSoSinhVien.Trim(), sv);
        }

        var emailsDaCo = new HashSet<string>(
            await _db.NguoiDungs.AsNoTracking().Select(n => n.Email).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        // UNIQUE (ma_sinh_vien, ma_dot) là partial → nạp cả bản ghi xoá mềm để phục hồi.
        var dangKyTheoSinhVien = new Dictionary<string, DangKyMon>(StringComparer.Ordinal);
        foreach (var dk in await _db.DangKyMons.IgnoreQueryFilters()
                     .Where(d => d.MaDot == dot.Id)
                     .OrderBy(d => d.DaXoa)
                     .ToListAsync(cancellationToken))
        {
            dangKyTheoSinhVien.TryAdd(dk.MaSinhVien, dk);
        }

        var maGiaoVuCap = await LayMaGiaoVuCapAsync(cancellationToken);
        var matKhauHash = BCrypt.Net.BCrypt.HashPassword(
            _configuration["Auth:DefaultPassword"] ?? "Abc123456@");

        var tenFile = string.IsNullOrWhiteSpace(request.TenFile) ? "api-import" : request.TenFile.Trim();
        if (tenFile.Length > 255) tenFile = tenFile[..255];

        // Đợt 2A: SV được đăng ký mới trong lượt import này (không gồm dòng bỏ qua trùng) sẽ nhận thông báo.
        var maNguoiDungSvMoi = new List<string>();

        for (var i = 0; i < request.DanhSach.Count; i++)
        {
            var dong = request.DanhSach[i];
            var soDong = dong.Dong > 0 ? dong.Dong : i + 1;
            var tenSheet = string.IsNullOrWhiteSpace(dong.Sheet) ? null : dong.Sheet.Trim();
            var nhanDong = tenSheet is null ? $"Dòng {soDong}" : $"Dòng {soDong} (sheet {tenSheet})";

            try
            {
                var maMonTrongFile = ChuanHoaMaMonQldt(dong.MaMonQldt);
                if (string.IsNullOrEmpty(maMonTrongFile))
                    throw new InvalidOperationException(
                        $"Thiếu Mã môn (Mã QLDT) — file Excel phải có mã {hocPhan.MaQldt} của học phần \"{hocPhan.TenHocPhan}\".");
                if (!string.Equals(maMonTrongFile, maQldtCanCo, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"Mã môn \"{dong.MaMonQldt?.Trim()}\" không khớp học phần \"{hocPhan.TenHocPhan}\" của đợt (cần {hocPhan.MaQldt}).");

                var mssv = (dong.MaSoSinhVien ?? string.Empty).Trim();
                var hoTen = (dong.HoTen ?? string.Empty).Trim();
                var lop = string.IsNullOrWhiteSpace(dong.Lop) ? null : dong.Lop.Trim();
                var khoa = string.IsNullOrWhiteSpace(dong.Khoa) ? null : dong.Khoa.Trim();
                var nganhHoc = string.IsNullOrWhiteSpace(dong.NganhHoc) ? null : dong.NganhHoc.Trim();
                var heDaoTao = string.IsNullOrWhiteSpace(dong.HeDaoTao) ? null : dong.HeDaoTao.Trim();

                if (string.IsNullOrWhiteSpace(mssv))
                    throw new InvalidOperationException("Mã số sinh viên không được để trống.");
                if (mssv.Length > 15)
                    throw new InvalidOperationException("Mã số sinh viên tối đa 15 ký tự.");
                if (hoTen.Length > 100)
                    throw new InvalidOperationException("Họ tên sinh viên tối đa 100 ký tự.");

                // ---- Sinh viên: dùng lại tài khoản cũ hoặc tạo mới ----
                sinhViens.TryGetValue(mssv, out var sinhVien);
                var taoTaiKhoan = sinhVien is null;
                NguoiDung? nguoiDungMoi = null;

                if (sinhVien is null)
                {
                    if (!request.TaoTaiKhoanThieu)
                        throw new InvalidOperationException(
                            $"Không tìm thấy sinh viên {mssv} và đã tắt tự tạo tài khoản.");

                    if (string.IsNullOrWhiteSpace(hoTen))
                        throw new InvalidOperationException(
                            $"Sinh viên {mssv} chưa có tài khoản — cần họ tên trong file để tạo tài khoản.");

                    if (!Regex.IsMatch(mssv, "^[A-Za-z0-9._-]+$"))
                        throw new InvalidOperationException(
                            $"Mã số sinh viên {mssv} có ký tự không hợp lệ nên không thể sinh email.");

                    var email = $"{mssv.ToLowerInvariant()}@sv.ute.udn.vn";
                    if (email.Length > 150)
                        throw new InvalidOperationException("Email sinh viên vượt quá 150 ký tự.");
                    if (emailsDaCo.Contains(email))
                        throw new InvalidOperationException($"Email {email} đã được tài khoản khác sử dụng.");

                    nguoiDungMoi = new NguoiDung
                    {
                        HoTen = hoTen,
                        Email = email,
                        VaiTro = VaiTro.SinhVien,
                        MatKhauHash = matKhauHash,
                        PhaiDoiMatKhau = false,
                        TrangThai = TrangThaiNguoiDung.HoatDong,
                        MaGiaoVuCap = maGiaoVuCap,
                        NgayCapTaiKhoan = DateOnly.FromDateTime(DateTime.UtcNow)
                    };

                    sinhVien = new SinhVien
                    {
                        MaNguoiDung = nguoiDungMoi.Id,
                        MaSoSinhVien = mssv,
                        Lop = lop,
                        Khoa = khoa,
                        NganhHoc = nganhHoc,
                        HeDaoTao = heDaoTao,
                        NguoiDung = nguoiDungMoi
                    };
                }
                else if (sinhVien.DaXoa)
                {
                    throw new InvalidOperationException(
                        $"Hồ sơ sinh viên {mssv} đã bị xoá. Khôi phục hồ sơ trước khi import.");
                }
                else if (sinhVien.NguoiDung is null || sinhVien.NguoiDung.DaXoa)
                {
                    throw new InvalidOperationException(
                        $"Tài khoản của sinh viên {mssv} đã bị xoá. Khôi phục tài khoản trước khi import.");
                }

                // ---- Đăng ký đã tồn tại: bỏ qua nếu cùng học phần, phục hồi nếu đã xoá mềm ----
                dangKyTheoSinhVien.TryGetValue(sinhVien.Id, out var dangKyCu);
                var laDangKyMoiLanNay = dangKyCu is null || dangKyCu.DaXoa;
                if (dangKyCu is not null && !dangKyCu.DaXoa)
                {
                    if (dangKyCu.MaHocPhan == hocPhan.Id)
                    {
                        ketQua.BoQua++;
                        ketQua.DaBoQua.Add(
                            $"{nhanDong}: {mssv} đã đăng ký {hocPhan.TenHocPhan} trong đợt — giữ nguyên.");
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"Sinh viên {mssv} đã đăng ký học phần khác trong đợt này. Xoá đăng ký cũ trước khi import.");
                }

                // ---- Ghi dữ liệu ----
                if (nguoiDungMoi is not null)
                {
                    _db.NguoiDungs.Add(nguoiDungMoi);
                    _db.SinhViens.Add(sinhVien);
                    _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                        HanhDong.Them, TenBang.NguoiDung, nguoiDungMoi.Id,
                        moTa: "Cấp tài khoản SinhVien (import đăng ký môn)",
                        giaTriMoi: new { nguoiDungMoi.Email, nguoiDungMoi.HoTen, nguoiDungMoi.VaiTro },
                        maNguoiDung: _currentUser.MaNguoiDung,
                        ip: _currentUser.IpAddress));
                }

                DangKyMon dangKy;
                var hanhDong = HanhDong.Them;

                if (dangKyCu is not null)
                {
                    // Phục hồi bản ghi xoá mềm thay vì insert mới (partial UNIQUE).
                    dangKy = dangKyCu;
                    dangKy.DaXoa = false;
                    dangKy.NgaySua = DateTime.UtcNow;
                    dangKy.MaHocPhan = hocPhan.Id;
                    dangKy.TrangThai = TrangThaiDangKyMon.DaDangKy;
                    hanhDong = HanhDong.Sua;
                }
                else
                {
                    dangKy = new DangKyMon
                    {
                        MaDot = dot.Id,
                        MaSinhVien = sinhVien.Id,
                        MaHocPhan = hocPhan.Id,
                        TrangThai = TrangThaiDangKyMon.DaDangKy
                    };
                    _db.DangKyMons.Add(dangKy);
                }

                _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                    hanhDong, TenBang.DangKyMon, dangKy.Id,
                    moTa: "Import đăng ký môn từ Excel",
                    giaTriMoi: new
                    {
                        dangKy.MaDot,
                        dangKy.MaSinhVien,
                        dangKy.MaHocPhan,
                        hocPhan.LoaiMon,
                        dangKy.TrangThai
                    },
                    maNguoiDung: _currentUser.MaNguoiDung,
                    ip: _currentUser.IpAddress));

                await _db.SaveChangesAsync(cancellationToken);

                // Chỉ cập nhật bộ nhớ đệm sau khi ghi thành công.
                if (taoTaiKhoan)
                {
                    sinhViens[mssv] = sinhVien;
                    emailsDaCo.Add(nguoiDungMoi!.Email);
                    ketQua.TaiKhoanMoi++;
                }

                dangKyTheoSinhVien[sinhVien.Id] = dangKy;
                ketQua.ThanhCong++;

                // Chỉ đăng ký mới/phục hồi mới ghi nhận gửi thông báo; dòng trùng đã continue ở trên.
                if (laDangKyMoiLanNay && !string.IsNullOrWhiteSpace(sinhVien.MaNguoiDung))
                    maNguoiDungSvMoi.Add(sinhVien.MaNguoiDung);
            }
            catch (Exception ex)
            {
                // Bỏ entity "Added" của dòng lỗi để không ghi nhầm sang dòng sau.
                foreach (var entry in _db.ChangeTracker.Entries()
                             .Where(e => e.State == EntityState.Added)
                             .ToList())
                {
                    entry.State = EntityState.Detached;
                }

                ketQua.ThatBai++;
                ketQua.Loi.Add($"{nhanDong}: {ex.Message}");
            }
        }

        // Thông báo cho SV vừa được đăng ký mới (lỗi gửi của từng SV không làm hỏng import).
        foreach (var maNguoiDungSv in maNguoiDungSvMoi.Distinct())
        {
            try
            {
                await _notifier.GuiAsync(
                    maNguoiDungSv,
                    LoaiSuKienThongBao.HeThong,
                    $"Đã đăng ký học phần {hocPhan.TenHocPhan}",
                    $"Bạn đã được đăng ký học phần {hocPhan.TenHocPhan} trong đợt {dot.TenDot}. "
                    + "Xem chi tiết tại mục \"Học phần đã đăng ký\".",
                    "/dang-ky-cua-toi",
                    guiMail: true,
                    cancellationToken);
            }
            catch
            {
                // Lỗi gửi thông báo/mail của 1 SV không được làm hỏng kết quả import.
            }
        }

        var lanImport = new LanImport
        {
            TenFile = tenFile,
            LoaiDuLieu = "dang_ky_mon",
            TongSoDong = ketQua.TongSoDong,
            ThanhCong = ketQua.ThanhCong,
            ThatBai = ketQua.ThatBai,
            NguoiThucHien = _currentUser.MaNguoiDung,
            NgayThucHien = DateTime.UtcNow
        };

        _db.LanImports.Add(lanImport);
        _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
            HanhDong.Them, TenBang.LanImport, lanImport.Id,
            moTa: $"Import đăng ký môn {hocPhan.TenHocPhan} từ file {tenFile}",
            giaTriMoi: new
            {
                lanImport.TenFile,
                hocPhan.Id,
                hocPhan.LoaiMon,
                ketQua.TongSoDong,
                ketQua.ThanhCong,
                ketQua.ThatBai,
                ketQua.BoQua,
                ketQua.TaiKhoanMoi
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress));

        await _db.SaveChangesAsync(cancellationToken);

        ketQua.MaLanImport = lanImport.Id;
        return ketQua;
    }

    public async Task XoaAsync(string maDot, string maDangKy, CancellationToken cancellationToken = default)
    {
        var dangKy = await _db.DangKyMons
            .FirstOrDefaultAsync(d => d.Id == maDangKy && d.MaDot == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đăng ký môn.");

        dangKy.DaXoa = true;
        dangKy.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.DangKyMon, dangKy.Id,
            moTa: "Xoá đăng ký môn của sinh viên",
            giaTriCu: new { dangKy.MaDot, dangKy.MaSinhVien, dangKy.MaHocPhan, dangKy.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private void KiemTraQuyenImportQldt()
    {
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.GiaoVu or VaiTro.TrungBoMon or VaiTro.Admin))
            throw AppException.Forbidden("Chỉ giáo vụ, Trưởng bộ môn hoặc Admin được import/đồng bộ danh mục học phần từ QLDT.");
    }

    public async Task<ImportQldtResponse> ImportQldtAsync(ImportQldtRequest request, CancellationToken cancellationToken = default)
    {
        KiemTraQuyenImportQldt();

        var ketQua = new ImportQldtResponse { TongSoDong = request.DanhSach.Count };
        var daThayMaQldt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var dong in request.DanhSach)
        {
            var viTri = dong.Dong > 0 ? $"Dòng {dong.Dong}" : "Dòng ?";
            var maQldt = (dong.MaQldt ?? string.Empty).Trim();
            try
            {
                if (string.IsNullOrWhiteSpace(maQldt))
                {
                    ketQua.ThatBai++;
                    ketQua.Loi.Add($"{viTri}: thiếu mã QLDT.");
                    continue;
                }
                if (!daThayMaQldt.Add(maQldt))
                {
                    ketQua.ThatBai++;
                    ketQua.Loi.Add($"{viTri}: mã QLDT {maQldt} bị trùng trong file.");
                    continue;
                }
                if (dong.SoTinChi is < 1 or > 20)
                {
                    ketQua.ThatBai++;
                    ketQua.Loi.Add($"{viTri} ({maQldt}): số tín chỉ phải trong khoảng 1–20.");
                    continue;
                }

                var hocPhan = await _db.HocPhans.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(h => h.MaQldt == maQldt, cancellationToken);

                if (hocPhan is null)
                {
                    var loaiMon = (dong.LoaiMon ?? string.Empty).Trim();
                    if (!LoaiHocPhan.HopLe(loaiMon))
                    {
                        ketQua.BoQua++;
                        ketQua.DaBoQua.Add($"{viTri} ({maQldt}): học phần chưa có trong danh mục và chưa chọn loại môn — bỏ qua.");
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(dong.TenHocPhan))
                    {
                        ketQua.ThatBai++;
                        ketQua.Loi.Add($"{viTri} ({maQldt}): thiếu tên học phần để tạo mới.");
                        continue;
                    }

                    hocPhan = new HocPhan
                    {
                        TenHocPhan = dong.TenHocPhan.Trim(),
                        LoaiMon = loaiMon,
                        HocKy = string.IsNullOrWhiteSpace(dong.HocKy) ? null : dong.HocKy.Trim(),
                        NamHoc = string.IsNullOrWhiteSpace(dong.NamHoc) ? null : dong.NamHoc.Trim(),
                        MaQldt = maQldt,
                        SoTinChi = dong.SoTinChi is null ? null : (short)dong.SoTinChi.Value,
                        NgayHieuLuc = dong.NgayHieuLuc
                    };
                    _db.HocPhans.Add(hocPhan);
                    await _db.SaveChangesAsync(cancellationToken);
                    ketQua.DaTaoMoi++;

                    await _audit.GhiAsync(
                        HanhDong.Them, TenBang.HocPhan, hocPhan.Id,
                        moTa: $"Import QLDT tạo học phần {hocPhan.TenHocPhan} ({maQldt})",
                        giaTriMoi: new { hocPhan.TenHocPhan, hocPhan.LoaiMon, hocPhan.MaQldt, hocPhan.NgayHieuLuc },
                        maNguoiDung: _currentUser.MaNguoiDung,
                        ip: _currentUser.IpAddress,
                        cancellationToken: cancellationToken);
                    continue;
                }

                var truoc = new { hocPhan.TenHocPhan, hocPhan.SoTinChi, hocPhan.NgayHieuLuc, hocPhan.HocKy, hocPhan.NamHoc };
                hocPhan.DaXoa = false;
                if (!string.IsNullOrWhiteSpace(dong.TenHocPhan)) hocPhan.TenHocPhan = dong.TenHocPhan.Trim();
                if (dong.SoTinChi is not null) hocPhan.SoTinChi = (short)dong.SoTinChi.Value;
                if (dong.NgayHieuLuc is not null) hocPhan.NgayHieuLuc = dong.NgayHieuLuc;
                if (!string.IsNullOrWhiteSpace(dong.HocKy)) hocPhan.HocKy = dong.HocKy.Trim();
                if (!string.IsNullOrWhiteSpace(dong.NamHoc)) hocPhan.NamHoc = dong.NamHoc.Trim();
                hocPhan.NgaySua = DateTime.UtcNow;
                await _db.SaveChangesAsync(cancellationToken);
                ketQua.DaCapNhat++;

                await _audit.GhiAsync(
                    HanhDong.Sua, TenBang.HocPhan, hocPhan.Id,
                    moTa: $"Import QLDT cập nhật học phần {hocPhan.TenHocPhan} ({maQldt})",
                    giaTriCu: truoc,
                    giaTriMoi: new { hocPhan.TenHocPhan, hocPhan.SoTinChi, hocPhan.NgayHieuLuc, hocPhan.HocKy, hocPhan.NamHoc },
                    maNguoiDung: _currentUser.MaNguoiDung,
                    ip: _currentUser.IpAddress,
                    cancellationToken: cancellationToken);
            }
            catch (Exception ex) when (ex is not AppException)
            {
                ketQua.ThatBai++;
                ketQua.Loi.Add($"{viTri} ({maQldt}): {ex.Message}");
            }
        }

        return ketQua;
    }

    // -------------------------------------------------------------------
    // Đồng bộ trực tiếp từ trang danh mục lớp học phần QLDT (xem trước → áp dụng)
    // -------------------------------------------------------------------
    private const string UrlDanhMucQldt = "https://qldt1.ute.udn.vn/sinh-vien/danh-muc-lop-hoc-phan";

    private static readonly HttpClient HttpQldt = TaoHttpQldt();

    private static HttpClient TaoHttpQldt()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) OJT-KhoaCongNgheSo-DongBoQLDT");
        return client;
    }

    /// <summary>Một dòng thô đọc từ bảng danh mục lớp học phần QLDT.</summary>
    public sealed class DongQldtTam
    {
        public required string MaQldtRaw { get; init; }
        public string? TenHocPhan { get; init; }
        public int? SoTinChi { get; init; }
        public DateOnly? NgayHieuLuc { get; init; }
    }

    private static string LamSachO(string html)
    {
        var khongTag = Regex.Replace(html, "<[^>]+>", " ");
        var daGiaiMa = System.Net.WebUtility.HtmlDecode(khongTag);
        return Regex.Replace(daGiaiMa, @"\s+", " ").Trim();
    }

    private static string ChuanHoaTieuDe(string s)
    {
        var khongDau = new string(s.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray()).Normalize(System.Text.NormalizationForm.FormC);
        return new string(khongDau.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    }

    /// <summary>Bóc bảng #tableLHP của trang danh mục QLDT thành các dòng thô (để xem trước/kiểm thử).</summary>
    public static List<DongQldtTam> TachDongQldt(string html)
    {
        var ketQua = new List<DongQldtTam>();
        var cacDong = Regex.Matches(html, @"<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var cot = new Dictionary<string, int>();
        var daTimTieuDe = false;

        foreach (Match dongBatDuoc in cacDong)
        {
            var cacO = Regex.Matches(dongBatDuoc.Groups[1].Value, @"<t[dh][^>]*>(.*?)</t[dh]>", RegexOptions.Singleline | RegexOptions.IgnoreCase)
                .Select(o => LamSachO(o.Groups[1].Value))
                .ToList();
            if (!daTimTieuDe)
            {
                for (var i = 0; i < cacO.Count; i++)
                {
                    var khoa = ChuanHoaTieuDe(cacO[i]);
                    if (khoa is "mahp" or "maqldt" or "mahocphan") cot["maQldt"] = i;
                    else if (khoa == "tenhocphan") cot["tenHocPhan"] = i;
                    else if (khoa is "sotc" or "sotinchi") cot["soTinChi"] = i;
                    else if (khoa == "ngayhieuluc") cot["ngayHieuLuc"] = i;
                }
                if (cot.ContainsKey("maQldt")) daTimTieuDe = true;
                continue;
            }

            string? Lay(int idx) => idx >= 0 && idx < cacO.Count ? cacO[idx] : null;
            var maRaw = Lay(cot.GetValueOrDefault("maQldt", -1));
            if (string.IsNullOrWhiteSpace(maRaw)) continue;

            int? soTc = null;
            var tcRaw = Lay(cot.GetValueOrDefault("soTinChi", -1));
            if (!string.IsNullOrWhiteSpace(tcRaw)
                && int.TryParse(tcRaw.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var tcDoubleInt))
            {
                soTc = tcDoubleInt;
            }
            else if (!string.IsNullOrWhiteSpace(tcRaw)
                     && double.TryParse(tcRaw.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out var tcDouble))
            {
                soTc = (int)Math.Round(tcDouble);
            }

            DateOnly? ngay = null;
            var ngayRaw = Lay(cot.GetValueOrDefault("ngayHieuLuc", -1));
            if (!string.IsNullOrWhiteSpace(ngayRaw)
                && DateOnly.TryParseExact(ngayRaw, ["dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd"],
                    System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var ngayParse))
            {
                ngay = ngayParse;
            }

            ketQua.Add(new DongQldtTam
            {
                MaQldtRaw = maRaw.Trim(),
                TenHocPhan = Lay(cot.GetValueOrDefault("tenHocPhan", -1)),
                SoTinChi = soTc,
                NgayHieuLuc = ngay
            });
        }

        return ketQua;
    }

    /// <summary>So sánh từng trường giữa QLDT và danh mục hiện tại để hiện chi tiết thay đổi khi xem trước.</summary>
    public static List<string> TinhCacThayDoi(
        string? tenHienTai, DateOnly? ngayHienTai, short? tcHienTai,
        string? tenQldt, DateOnly? ngayQldt, int? tcQldt)
    {
        var ketQua = new List<string>();
        if (!string.IsNullOrWhiteSpace(tenQldt) && tenQldt.Trim() != (tenHienTai ?? string.Empty).Trim())
            ketQua.Add($"Tên học phần: {tenHienTai ?? "—"} → {tenQldt.Trim()}");
        if (ngayQldt.HasValue && ngayQldt.Value != ngayHienTai)
            ketQua.Add($"Ngày hiệu lực: {(ngayHienTai?.ToString("dd/MM/yyyy") ?? "chưa có")} → {ngayQldt.Value:dd/MM/yyyy}");
        if (tcQldt.HasValue && tcQldt.Value != tcHienTai)
            ketQua.Add($"Số tín chỉ: {(tcHienTai?.ToString() ?? "chưa có")} → {tcQldt.Value}");
        return ketQua;
    }

    public async Task<DongBoQldtPreviewResponse> XemTruocDongBoQldtAsync(CancellationToken cancellationToken = default)
    {
        KiemTraQuyenImportQldt();

        string html;
        try
        {
            html = await HttpQldt.GetStringAsync(UrlDanhMucQldt, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new AppException(
                "Không tải được trang danh mục lớp học phần của QLDT (mạng/QLDT không phản hồi). Hãy dùng nút Import Excel thay thế.",
                502,
                new Dictionary<string, string[]> { ["dongBoQldt"] = new[] { "Đồng bộ trực tiếp thất bại — có thể import Excel từ QLDT thay thế." } });
        }

        var cacDong = TachDongQldt(html);
        var cacHocPhan = await _db.HocPhans.AsNoTracking()
            .Where(h => h.MaQldt != null)
            .Select(h => new { h.Id, h.MaQldt, h.TenHocPhan, h.SoTinChi, h.NgayHieuLuc })
            .ToListAsync(cancellationToken);
        var theoMaSo = new Dictionary<string, (string MaQldt, string Ten, short? Tc, DateOnly? Ngay)>(StringComparer.Ordinal);
        foreach (var hp in cacHocPhan)
        {
            var so = Regex.Replace(hp.MaQldt ?? string.Empty, "[^0-9]", string.Empty);
            if (so.Length > 0 && !theoMaSo.ContainsKey(so))
                theoMaSo[so] = (hp.MaQldt!, hp.TenHocPhan, hp.SoTinChi, hp.NgayHieuLuc);
        }

        var preview = new DongBoQldtPreviewResponse { TongDongQLDT = cacDong.Count };
        foreach (var dong in cacDong)
        {
            var so = Regex.Replace(dong.MaQldtRaw, "[^0-9]", string.Empty);
            if (so.Length == 0) continue;

            if (!theoMaSo.TryGetValue(so, out var hienTai))
            {
                // Chưa có trong danh mục: chỉ đưa vào diện tạo mới khi là HỌC PHẦN THỰC TẬP OJT của khoa
                // (thực tập tốt nghiệp hoặc học kỳ doanh nghiệp; tên khoa cũ "CNTT/CongNgheThongTin"
                // hoặc tên mới "CongNgheSo/CNS") — đồ án/ngoại ngữ chỉ nằm trong danh mục QLDT, không thuộc loại đợt HKDN/TTTN.
                // Khử trùng theo mã số để các dòng KD… không nhân đôi cùng một học phần.
                if (string.IsNullOrWhiteSpace(dong.TenHocPhan)) continue;
                var tenChuanHoa = ChuanHoaTieuDe(dong.TenHocPhan);
                var laMonOjt = tenChuanHoa.Contains("thuctap") || tenChuanHoa.Contains("hockydoanhnghiep");
                if (!laMonOjt) continue;
                if (!tenChuanHoa.Contains("cntt") && !tenChuanHoa.Contains("congnghethongtin")
                    && !tenChuanHoa.Contains("congngheso") && !tenChuanHoa.Contains("cns")) continue;
                if (preview.DanhSach.Any(d => Regex.Replace(d.MaQldtQLDT, "[^0-9]", string.Empty) == so)) continue;
                preview.DanhSach.Add(new DongXemTruocQldt
                {
                    MaQldt = dong.MaQldtRaw.Trim(),
                    MaQldtQLDT = dong.MaQldtRaw,
                    TenHocPhanQLDT = dong.TenHocPhan,
                    SoTinChiQLDT = dong.SoTinChi,
                    NgayHieuLucQLDT = dong.NgayHieuLuc,
                    TaoMoi = true,
                    SeThayDoi = false,
                    CacThayDoi = { "Tạo học phần mới (chưa có trong danh mục)" }
                });
                preview.SoDongTaoMoi++;
                continue;
            }

            var cacThayDoi = TinhCacThayDoi(hienTai.Ten, hienTai.Ngay, hienTai.Tc, dong.TenHocPhan, dong.NgayHieuLuc, dong.SoTinChi);
            preview.DanhSach.Add(new DongXemTruocQldt
            {
                MaQldt = hienTai.MaQldt,
                MaQldtQLDT = dong.MaQldtRaw,
                TenHocPhanQLDT = dong.TenHocPhan,
                SoTinChiQLDT = dong.SoTinChi,
                NgayHieuLucQLDT = dong.NgayHieuLuc,
                TenHocPhanHienTai = hienTai.Ten,
                NgayHieuLucHienTai = hienTai.Ngay,
                SoTinChiHienTai = hienTai.Tc,
                SeThayDoi = cacThayDoi.Count > 0,
                CacThayDoi = cacThayDoi
            });
        }
        preview.SoDongKhopDanhMuc = preview.DanhSach.Count(d => !d.TaoMoi);
        return preview;
    }

    public async Task<List<DangKyCuaToiResponse>> CuaToiAsync(CancellationToken cancellationToken = default)
    {
        var maSinhVien = _currentUser.MaSinhVien;
        if (string.IsNullOrWhiteSpace(maSinhVien))
            throw AppException.Forbidden("Chỉ sinh viên mới xem được đăng ký môn của mình.");

        return await _db.DangKyMons.AsNoTracking()
            .Where(d => d.MaSinhVien == maSinhVien)
            .OrderByDescending(d => d.NgayTao)
            .Select(d => new DangKyCuaToiResponse
            {
                MaDangKy = d.Id,
                MaDot = d.MaDot,
                TenDot = d.DotOjt != null ? d.DotOjt.TenDot : string.Empty,
                HocKy = d.DotOjt != null ? d.DotOjt.HocKy : string.Empty,
                NamHoc = d.DotOjt != null ? d.DotOjt.NamHoc : string.Empty,
                MaHocPhan = d.MaHocPhan,
                MaQldt = d.HocPhan != null ? d.HocPhan.MaQldt : null,
                TenHocPhan = d.HocPhan != null ? d.HocPhan.TenHocPhan : string.Empty,
                LoaiMon = d.HocPhan != null ? d.HocPhan.LoaiMon : string.Empty,
                SoTinChi = d.HocPhan != null ? d.HocPhan.SoTinChi : null,
                TrangThai = d.TrangThai,
                NgayDangKy = d.NgayTao
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<string?> LayMaGiaoVuCapAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.VaiTro != VaiTro.GiaoVu) return null;

        return await _db.GiaoVus.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => g.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
