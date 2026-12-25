using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Audit;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Phiên thực tập: giáo vụ tạo sau khi SV được tiếp nhận, gán GVHD (tối đa 15 SV/đợt),
/// đổi trạng thái và xoá mềm (P3.1).
/// </summary>
public class PhienOjtService : IPhienOjtService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IConfiguration _configuration;

    public PhienOjtService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _configuration = configuration;
    }

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    public async Task<PagedResult<PhienOjtResponse>> DanhSachAsync(PhienOjtQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.PhienOjts.AsNoTracking(), cancellationToken);

        // Phiên chỉ hiển thị khi SV (+tài khoản), doanh nghiệp và đợt chưa bị xoá mềm:
        // projection bên dưới join các bảng này theo query filter (bỏ bản ghi thừa),
        // nên Count cũng phải áp cùng điều kiện để totalItems khớp số Items thực tế.
        q = q.Where(p => _db.SinhViens.Any(s => s.Id == p.MaSinhVien && _db.NguoiDungs.Any(u => u.Id == s.MaNguoiDung))
                         && _db.DoanhNghieps.Any(d => d.Id == p.MaDoanhNghiep)
                         && _db.DotOjts.Any(d => d.Id == p.MaDot));

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(p => p.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.MaSinhVien))
            q = q.Where(p => p.MaSinhVien == query.MaSinhVien);

        if (!string.IsNullOrWhiteSpace(query.MaGiangVien))
            q = q.Where(p => p.MaGiangVien == query.MaGiangVien);

        if (!string.IsNullOrWhiteSpace(query.MaDoanhNghiep))
            q = q.Where(p => p.MaDoanhNghiep == query.MaDoanhNghiep);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(p => p.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(p => p.ViTriThucTap != null && p.ViTriThucTap.ToLower().Contains(tk)
                             || (p.SinhVien != null && (p.SinhVien.MaSoSinhVien.ToLower().Contains(tk)
                                                        || p.SinhVien.NguoiDung.HoTen.ToLower().Contains(tk)))
                             || (p.DoanhNghiep != null && p.DoanhNghiep.TenDoanhNghiep.ToLower().Contains(tk)));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(p => p.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PhienOjtResponse
            {
                MaPhien = p.Id,
                MaDot = p.MaDot,
                TenDot = p.DotOjt != null ? p.DotOjt.TenDot : null,
                MaSinhVien = p.MaSinhVien,
                MaSoSinhVien = p.SinhVien != null ? p.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = p.SinhVien != null ? p.SinhVien.NguoiDung.HoTen : null,
                EmailSinhVien = p.SinhVien != null ? p.SinhVien.NguoiDung.Email : null,
                Lop = p.SinhVien != null ? p.SinhVien.Lop : null,
                NganhHoc = p.SinhVien != null ? p.SinhVien.NganhHoc : null,
                MaDoanhNghiep = p.MaDoanhNghiep,
                TenDoanhNghiep = p.DoanhNghiep != null ? p.DoanhNghiep.TenDoanhNghiep : null,
                MaNhanVien = p.MaNhanVien,
                TenNhanVien = p.NhanVien != null && p.NhanVien.NguoiDung != null
                    ? p.NhanVien.NguoiDung.HoTen : null,
                MaGiangVien = p.MaGiangVien,
                TenGiangVien = p.GiangVien != null && p.GiangVien.NguoiDung != null
                    ? p.GiangVien.NguoiDung.HoTen : null,
                MaHoSoUngTuyen = p.MaHoSoUngTuyen,
                ViTriThucTap = p.ViTriThucTap,
                NgayBatDau = p.NgayBatDau,
                NgayKetThuc = p.NgayKetThuc,
                TrangThai = p.TrangThai,
                LaPhienChinh = p.LaPhienChinh,
                LyDoNghi = p.LyDoNghi,
                NgayNghi = p.NgayNghi,
                GhiChu = p.GhiChu,
                SoNhatKy = _db.NhatKyTuans.Count(n => n.MaPhien == p.Id),
                SoBaiNop = _db.BaiNops.Count(b => b.MaPhien == p.Id),
                SoNhatKyDaDuyet = _db.NhatKyTuans.Count(n => n.MaPhien == p.Id && n.TrangThaiDuyet == TrangThaiDuyetNhatKy.DaDuyet),
                SoNhatKyChoDuyet = _db.NhatKyTuans.Count(n => n.MaPhien == p.Id && n.TrangThaiDuyet == TrangThaiDuyetNhatKy.ChoDuyet),
                NgayTao = p.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<PhienOjtResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<PhienOjtResponse> ChiTietAsync(string maPhien, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts.AsNoTracking()
            .Include(p => p.DotOjt)
            .Include(p => p.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(p => p.DoanhNghiep)
            .Include(p => p.NhanVien).ThenInclude(n => n!.NguoiDung)
            .Include(p => p.GiangVien).ThenInclude(g => g!.NguoiDung)
            .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        await KiemTraQuyenXemAsync(phien, cancellationToken);

        return Map(phien,
            await _db.NhatKyTuans.CountAsync(n => n.MaPhien == maPhien, cancellationToken),
            await _db.BaiNops.CountAsync(b => b.MaPhien == maPhien, cancellationToken),
            await _db.NhatKyTuans.CountAsync(n => n.MaPhien == maPhien && n.TrangThaiDuyet == TrangThaiDuyetNhatKy.DaDuyet, cancellationToken),
            await _db.NhatKyTuans.CountAsync(n => n.MaPhien == maPhien && n.TrangThaiDuyet == TrangThaiDuyetNhatKy.ChoDuyet, cancellationToken));
    }

    public async Task<PhienOjtResponse> TaoAsync(TaoPhienOjtRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể tạo phiên thực tập.");

        var sv = await _db.SinhViens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.MaSinhVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy sinh viên.");

        // SV chỉ được thêm vào thực tập khi đã đăng ký học phần (DaDangKy) trong đợt này —
        // danh sách import/gán tập trung theo từng môn đều dựa trên đăng ký môn tương ứng.
        var daDangKy = await _db.DangKyMons.AsNoTracking().AnyAsync(
            d => d.MaSinhVien == sv.Id && d.MaDot == dot.Id && d.TrangThai == TrangThaiDangKyMon.DaDangKy,
            cancellationToken);
        if (!daDangKy)
        {
            throw new AppException(
                "Sinh viên chưa đăng ký học phần nào trong đợt này nên chưa thể thêm vào thực tập. Hãy import đăng ký môn cho sinh viên trước.",
                422,
                new Dictionary<string, string[]> { ["maSinhVien"] = new[] { "Sinh viên chưa đăng ký môn trong đợt này." } });
        }

        var dn = await _db.DoanhNghieps.LayDoanhNghiepHoacNemAsync(request.MaDoanhNghiep, cancellationToken);

        var maNhanVien = request.MaNhanVien;
        if (!string.IsNullOrWhiteSpace(request.MaHoSoUngTuyen))
        {
            await KiemTraHoSoAsync(request.MaHoSoUngTuyen, sv.Id, dn.Id, cancellationToken);

            // HR đã gán mentor ở bước lọc hồ sơ → mặc định dùng lại khi giáo vụ tạo phiên.
            if (string.IsNullOrWhiteSpace(maNhanVien))
            {
                maNhanVien = await _db.HoSoUngTuyens.AsNoTracking()
                    .Where(h => h.Id == request.MaHoSoUngTuyen)
                    .Select(h => h.MaMentor)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        maNhanVien = await KiemTraNhanVienAsync(maNhanVien, dn.Id, cancellationToken);
        var maGiangVien = await KiemTraGiangVienAsync(request.MaGiangVien, dot.Id, null, cancellationToken);

        // Đợt 2A: chỉ chặn trùng PHÊN CHÍNH (partial unique la_phien_chinh) — phiên phụ không tạo qua đường này.
        var daCoPhienChinh = await _db.PhienOjts
            .AnyAsync(p => p.MaSinhVien == sv.Id && p.MaDot == dot.Id && p.LaPhienChinh, cancellationToken);

        if (daCoPhienChinh)
            throw AppException.Conflict("Sinh viên đã có phiên chính trong đợt này.");

        var phien = new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = sv.Id,
            MaDoanhNghiep = dn.Id,
            MaNhanVien = maNhanVien,
            MaGiangVien = maGiangVien,
            MaHoSoUngTuyen = string.IsNullOrWhiteSpace(request.MaHoSoUngTuyen) ? null : request.MaHoSoUngTuyen,
            ViTriThucTap = request.ViTriThucTap?.Trim(),
            // Fallback: khung đợt (NgayBatDau/NgayKetThuc) khi UI ẩn ô nhập — đợt không có thời gian thực tập chung.
            NgayBatDau = request.NgayBatDau ?? dot.NgayBatDau,
            NgayKetThuc = request.NgayKetThuc ?? dot.NgayKetThuc,
            TrangThai = TrangThaiPhienOjt.DangThucTap,
            GhiChu = request.GhiChu
        };

        _db.PhienOjts.Add(phien);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.PhienOjt, phien.Id,
            moTa: "Tạo phiên thực tập",
            giaTriMoi: new { phien.MaDot, phien.MaSinhVien, phien.MaDoanhNghiep, phien.MaGiangVien, phien.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(phien.Id, cancellationToken);
    }

    /// <summary>
    /// Import danh sách phân công thực tập theo mẫu QĐ HKDN. Mỗi dòng độc lập:
    /// dòng lỗi được báo lại, các dòng hợp lệ vẫn được tạo. Sinh viên/doanh nghiệp
    /// chưa có sẽ được tạo tự động (tài khoản dùng mật khẩu mặc định, doanh nghiệp
    /// dùng MST tạm) nếu bật tùy chọn tương ứng.
    /// </summary>
    public async Task<ImportPhienOjtResponse> ImportAsync(ImportPhienOjtRequest request, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể import phiên thực tập.");

        var ketQua = new ImportPhienOjtResponse { TongSoDong = request.DanhSach.Count };

        // File phân công xuất từ danh sách đăng ký: chỉ nhận sinh viên đã đăng ký học phần trong đợt.
        HashSet<string>? mssvDaDangKy = null;
        if (request.ChiNhanSinhVienDaDangKy)
        {
            mssvDaDangKy = new HashSet<string>(
                await _db.DangKyMons.AsNoTracking()
                    .Where(d => d.MaDot == dot.Id && d.TrangThai == TrangThaiDangKyMon.DaDangKy)
                    .Select(d => d.SinhVien!.MaSoSinhVien)
                    .ToListAsync(cancellationToken),
                StringComparer.OrdinalIgnoreCase);
        }

        // Nạp trước dữ liệu tham chiếu để tránh 3–4 truy vấn cho mỗi dòng.
        var sinhViens = new Dictionary<string, SinhVien>(StringComparer.OrdinalIgnoreCase);
        foreach (var sv in await _db.SinhViens.AsNoTracking()
                     .Include(s => s.NguoiDung)
                     .ToListAsync(cancellationToken))
        {
            sinhViens.TryAdd(sv.MaSoSinhVien.Trim(), sv);
        }

        var emailsDaCo = new HashSet<string>(
            await _db.NguoiDungs.AsNoTracking().Select(n => n.Email).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var doanhNghieps = await _db.DoanhNghieps.AsNoTracking().ToListAsync(cancellationToken);
        var doanhNghiepTheoTen = new Dictionary<string, DoanhNghiep>(StringComparer.Ordinal);
        var doanhNghiepTheoTenNgan = new Dictionary<string, DoanhNghiep>(StringComparer.Ordinal);
        foreach (var dn in doanhNghieps)
        {
            doanhNghiepTheoTen.TryAdd(ChuanHoaTen(dn.TenDoanhNghiep), dn);
            doanhNghiepTheoTenNgan.TryAdd(ChuanHoaTenNgan(dn.TenDoanhNghiep), dn);
        }

        var giangViens = await _db.GiangViens.AsNoTracking()
            .Include(g => g.NguoiDung)
            .ToListAsync(cancellationToken);

        // Mentor doanh nghiệp: khớp theo email hoặc họ tên trong cùng một doanh nghiệp.
        var nhanViens = await _db.NhanVienDns.AsNoTracking()
            .Include(n => n.NguoiDung)
            .ToListAsync(cancellationToken);
        var nhanVienTheoEmail = new Dictionary<(string MaDoanhNghiep, string Email), NhanVienDn>();
        var nhanVienTheoTen = new Dictionary<(string MaDoanhNghiep, string Ten), NhanVienDn>();
        foreach (var nv in nhanViens)
        {
            if (!string.IsNullOrWhiteSpace(nv.NguoiDung?.Email))
                nhanVienTheoEmail.TryAdd(
                    (nv.MaDoanhNghiep, nv.NguoiDung!.Email.Trim().ToLowerInvariant()), nv);
            if (!string.IsNullOrWhiteSpace(nv.NguoiDung?.HoTen))
                nhanVienTheoTen.TryAdd((nv.MaDoanhNghiep, ChuanHoaTen(nv.NguoiDung!.HoTen)), nv);
        }

        var maGiangVienMacDinh = KiemTraGiangVienMacDinh(giangViens, request.MaGiangVienMacDinh);
        var maDoanhNghiepMacDinh = KiemTraDoanhNghiepMacDinh(doanhNghieps, request.MaDoanhNghiepMacDinh);

        // Đợt 2A: chỉ phiên CHÍNH quyết định bỏ qua/khôi phục khi import (nạp cả bản ghi xoá mềm để khôi phục);
        // phiên phụ của SV không chặn import tạo phiên chính.
        var phienTheoSinhVien = new Dictionary<string, PhienOjt>(StringComparer.Ordinal);
        foreach (var p in await _db.PhienOjts.IgnoreQueryFilters()
                     .Where(p => p.MaDot == dot.Id && p.LaPhienChinh)
                     .ToListAsync(cancellationToken))
        {
            phienTheoSinhVien.TryAdd(p.MaSinhVien, p);
        }

        var soSvTheoGiangVien = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == dot.Id
                        && p.LaPhienChinh
                        && p.MaGiangVien != null
                        && (p.TrangThai == TrangThaiPhienOjt.DangThucTap
                            || p.TrangThai == TrangThaiPhienOjt.BaoLuu
                            || p.TrangThai == TrangThaiPhienOjt.Ngung))
            .GroupBy(p => p.MaGiangVien!)
            .Select(g => new { MaGiangVien = g.Key, SoLuong = g.Count() })
            .ToDictionaryAsync(x => x.MaGiangVien, x => x.SoLuong, cancellationToken);

        var maGiaoVuCap = await LayMaGiaoVuCapAsync(cancellationToken);
        var matKhauHash = BCrypt.Net.BCrypt.HashPassword(
            _configuration["Auth:DefaultPassword"] ?? "Abc123456@");
        var mstDaDung = new HashSet<string>(doanhNghieps.Select(d => d.MaSoThue), StringComparer.OrdinalIgnoreCase);

        var tenFile = string.IsNullOrWhiteSpace(request.TenFile) ? "api-import" : request.TenFile.Trim();
        if (tenFile.Length > 255) tenFile = tenFile[..255];

        for (var i = 0; i < request.DanhSach.Count; i++)
        {
            var dong = request.DanhSach[i];
            var soDong = dong.Dong > 0 ? dong.Dong : i + 1;
            var tenSheet = string.IsNullOrWhiteSpace(dong.Sheet) ? null : dong.Sheet.Trim();
            var nhanDong = tenSheet is null ? $"Dòng {soDong}" : $"Dòng {soDong} (sheet {tenSheet})";

            try
            {
                var mssv = (dong.MaSoSinhVien ?? string.Empty).Trim();
                var hoTen = (dong.HoTenSinhVien ?? string.Empty).Trim();
                var tenDonVi = (dong.TenDonVi ?? string.Empty).Trim();
                var diaChi = string.IsNullOrWhiteSpace(dong.DiaChi) ? null : dong.DiaChi.Trim();

                if (string.IsNullOrWhiteSpace(mssv))
                    throw new InvalidOperationException("Mã số sinh viên không được để trống.");
                if (mssv.Length > 15)
                    throw new InvalidOperationException("Mã số sinh viên tối đa 15 ký tự.");
                if (string.IsNullOrWhiteSpace(hoTen))
                    throw new InvalidOperationException("Họ tên sinh viên không được để trống.");
                if (hoTen.Length > 100)
                    throw new InvalidOperationException("Họ tên sinh viên tối đa 100 ký tự.");
                if (tenDonVi.Length > 150)
                    throw new InvalidOperationException("Tên đơn vị thực tập tối đa 150 ký tự.");
                if (diaChi is { Length: > 255 })
                    throw new InvalidOperationException("Địa chỉ tối đa 255 ký tự.");

                var (ngayBatDau, ngayKetThuc) = DocThoiGianThucTap(dong.ThoiGianThucTap, dot);
                if (ngayBatDau > ngayKetThuc)
                    throw new InvalidOperationException("Ngày bắt đầu thực tập phải trước ngày kết thúc.");

                if (mssvDaDangKy is not null && !mssvDaDangKy.Contains(mssv))
                    throw new InvalidOperationException(
                        $"Sinh viên {mssv} chưa đăng ký học phần trong đợt này — kiểm tra lại danh sách đăng ký.");

                // ---- Sinh viên: dùng lại tài khoản cũ hoặc tạo mới ----
                sinhViens.TryGetValue(mssv, out var sinhVien);
                var taoTaiKhoan = sinhVien is null;
                NguoiDung? nguoiDungMoi = null;

                if (sinhVien is null)
                {
                    if (!request.TaoTaiKhoanThieu)
                        throw new InvalidOperationException(
                            $"Không tìm thấy sinh viên {mssv} và đã tắt tự tạo tài khoản.");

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
                        NguoiDung = nguoiDungMoi
                    };
                }
                else if (sinhVien.NguoiDung is null || sinhVien.NguoiDung.DaXoa)
                {
                    throw new InvalidOperationException(
                        $"Tài khoản của sinh viên {mssv} đã bị xoá. Khôi phục tài khoản trước khi import.");
                }

                // ---- Phiên đã tồn tại thì bỏ qua, bản ghi xoá mềm thì phục hồi ----
                phienTheoSinhVien.TryGetValue(sinhVien.Id, out var phienCu);
                if (phienCu is not null && !phienCu.DaXoa)
                {
                    ketQua.BoQua++;
                    ketQua.DaBoQua.Add($"{nhanDong}: {mssv} đã có phiên thực tập trong đợt — giữ nguyên.");
                    continue;
                }

                // ---- Doanh nghiệp: khớp theo tên, chưa có thì tạo với MST tạm ----
                DoanhNghiep? doanhNghiep;
                var taoDoanhNghiep = false;

                if (string.IsNullOrWhiteSpace(tenDonVi))
                {
                    if (maDoanhNghiepMacDinh is null)
                        throw new InvalidOperationException(
                            "Đơn vị thực tập để trống và chưa chọn doanh nghiệp mặc định.");

                    doanhNghiep = doanhNghieps.First(d => d.Id == maDoanhNghiepMacDinh);
                }
                else
                {
                    doanhNghiepTheoTen.TryGetValue(ChuanHoaTen(tenDonVi), out doanhNghiep);
                    if (doanhNghiep is null)
                        doanhNghiepTheoTenNgan.TryGetValue(ChuanHoaTenNgan(tenDonVi), out doanhNghiep);

                    if (doanhNghiep is null)
                    {
                        if (!request.TaoDoanhNghiepThieu)
                            throw new InvalidOperationException(
                                $"Không tìm thấy doanh nghiệp \"{tenDonVi}\" và đã tắt tự tạo doanh nghiệp.");

                        doanhNghiep = new DoanhNghiep
                        {
                            TenDoanhNghiep = tenDonVi,
                            MaSoThue = TaoMaSoThueTam(mstDaDung),
                            DiaChiTruSo = diaChi,
                            DiaChiChiNhanhThucTap = diaChi,
                            LoaiDoanhNghiep = LoaiDoanhNghiep.NgoaiLienKet,
                            TrangThai = TrangThaiDoanhNghiep.ChoPhepTaoTaiKhoan,
                            GhiChu = "Tạo tự động khi import phiên thực tập — cần cập nhật mã số thuế thật và tờ trình nếu là doanh nghiệp ngoài."
                        };
                        taoDoanhNghiep = true;
                    }
                }

                // ---- Mentor doanh nghiệp: khớp email/tên trong cùng doanh nghiệp, chưa có thì tạo hồ sơ ----
                NhanVienDn? nhanVien = null;
                var taoNhanVien = false;
                var tenMentor = dong.TenNhanVienHuongDan?.Trim();
                var emailMentor = dong.EmailNhanVienHuongDan?.Trim();
                var sdtMentor = dong.SoDienThoaiNhanVienHuongDan?.Trim();

                if (!string.IsNullOrWhiteSpace(emailMentor))
                {
                    if (emailMentor.Length > 150)
                        throw new InvalidOperationException("Email mentor tối đa 150 ký tự.");
                    if (!Regex.IsMatch(emailMentor, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                        throw new InvalidOperationException($"Email mentor \"{emailMentor}\" không đúng định dạng.");
                }
                if (tenMentor is { Length: > 100 })
                    throw new InvalidOperationException("Tên mentor tối đa 100 ký tự.");
                if (sdtMentor is { Length: > 15 })
                    throw new InvalidOperationException("Số điện thoại mentor tối đa 15 ký tự.");

                if (!string.IsNullOrWhiteSpace(emailMentor) || !string.IsNullOrWhiteSpace(tenMentor))
                {
                    if (!string.IsNullOrWhiteSpace(emailMentor))
                        nhanVienTheoEmail.TryGetValue((doanhNghiep!.Id, emailMentor.ToLowerInvariant()), out nhanVien);

                    if (nhanVien is null && !string.IsNullOrWhiteSpace(tenMentor))
                        nhanVienTheoTen.TryGetValue((doanhNghiep!.Id, ChuanHoaTen(tenMentor)), out nhanVien);

                    if (nhanVien is null)
                    {
                        if (!request.TaoNhanVienHuongDanThieu)
                            throw new InvalidOperationException(
                                $"Không tìm thấy mentor \"{tenMentor ?? emailMentor}\" trong doanh nghiệp {doanhNghiep!.TenDoanhNghiep} và đã tắt tự tạo mentor.");

                        var emailNv = emailMentor;
                        if (string.IsNullOrWhiteSpace(emailNv))
                            emailNv = $"mentor-{Guid.NewGuid():N}@ojt.local";
                        else if (emailsDaCo.Contains(emailNv))
                            throw new InvalidOperationException(
                                $"Email mentor {emailNv} đã được tài khoản khác sử dụng.");

                        var nguoiDungNv = new NguoiDung
                        {
                            HoTen = tenMentor ?? emailNv,
                            Email = emailNv.ToLowerInvariant(),
                            VaiTro = VaiTro.NhanVienDN,
                            // Không cấp mật khẩu: mentor chỉ là hồ sơ hướng dẫn, không đăng nhập được.
                            MatKhauHash = null,
                            PhaiDoiMatKhau = false,
                            SoDienThoai = string.IsNullOrWhiteSpace(sdtMentor) ? null : sdtMentor,
                            TrangThai = TrangThaiNguoiDung.HoatDong,
                            MaGiaoVuCap = maGiaoVuCap,
                            NgayCapTaiKhoan = DateOnly.FromDateTime(DateTime.UtcNow)
                        };

                        nhanVien = new NhanVienDn
                        {
                            MaDoanhNghiep = doanhNghiep!.Id,
                            MaNguoiDung = nguoiDungNv.Id,
                            NguoiDung = nguoiDungNv,
                            VaiTroNoiBo = VaiTroNoiBo.Mentor
                        };

                        _db.NguoiDungs.Add(nguoiDungNv);
                        _db.NhanVienDns.Add(nhanVien);
                        _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                            HanhDong.Them, TenBang.NhanVienDn, nhanVien.Id,
                            moTa: "Tạo hồ sơ mentor từ import phiên thực tập (không cấp mật khẩu đăng nhập)",
                            giaTriMoi: new { nguoiDungNv.Email, nguoiDungNv.HoTen, doanhNghiep!.TenDoanhNghiep },
                            maNguoiDung: _currentUser.MaNguoiDung,
                            ip: _currentUser.IpAddress));

                        taoNhanVien = true;
                    }
                }

                // ---- Giảng viên hướng dẫn: mã GV / email / họ tên ----
                var maGiangVien = maGiangVienMacDinh;
                if (!string.IsNullOrWhiteSpace(dong.GiangVienHuongDan))
                {
                    var giangVienNhap = TimGiangVien(giangViens, dong.GiangVienHuongDan.Trim())
                        ?? throw new InvalidOperationException(
                            $"Không tìm thấy giảng viên \"{dong.GiangVienHuongDan.Trim()}\".");

                    maGiangVien = giangVienNhap.Id;
                }

                if (maGiangVien is not null)
                {
                    var giangVien = giangViens.First(g => g.Id == maGiangVien);
                    var toiDa = giangVien.SoSinhVienToiDa is > 0
                        ? Math.Min(giangVien.SoSinhVienToiDa.Value, GioiHanP3.SoSinhVienToiDaCuaGiangVien)
                        : GioiHanP3.SoSinhVienToiDaCuaGiangVien;
                    var daHuongDan = soSvTheoGiangVien.GetValueOrDefault(maGiangVien);

                    if (daHuongDan >= toiDa)
                        throw new InvalidOperationException(
                            $"Giảng viên {giangVien.NguoiDung?.HoTen ?? giangVien.MaSoGiangVien} đã hướng dẫn {daHuongDan}/{toiDa} sinh viên trong đợt này.");
                }

                // ---- Ghi dữ liệu ----
                if (nguoiDungMoi is not null)
                {
                    _db.NguoiDungs.Add(nguoiDungMoi);
                    _db.SinhViens.Add(sinhVien);
                    _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                        HanhDong.Them, TenBang.NguoiDung, nguoiDungMoi.Id,
                        moTa: "Cấp tài khoản SinhVien (import phiên thực tập)",
                        giaTriMoi: new { nguoiDungMoi.Email, nguoiDungMoi.HoTen, nguoiDungMoi.VaiTro },
                        maNguoiDung: _currentUser.MaNguoiDung,
                        ip: _currentUser.IpAddress));
                }

                if (taoDoanhNghiep)
                {
                    _db.DoanhNghieps.Add(doanhNghiep!);
                    _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                        HanhDong.Them, TenBang.DoanhNghiep, doanhNghiep!.Id,
                        moTa: $"Tạo doanh nghiệp từ import phiên thực tập: {doanhNghiep.TenDoanhNghiep}",
                        giaTriMoi: new
                        {
                            doanhNghiep.TenDoanhNghiep,
                            doanhNghiep.MaSoThue,
                            doanhNghiep.LoaiDoanhNghiep,
                            doanhNghiep.TrangThai
                        },
                        maNguoiDung: _currentUser.MaNguoiDung,
                        ip: _currentUser.IpAddress));
                }

                PhienOjt phien;
                var hanhDongPhien = HanhDong.Them;

                if (phienCu is not null)
                {
                    // Phục hồi bản ghi xoá mềm thay vì insert mới (UNIQUE toàn phần).
                    phien = phienCu;
                    phien.DaXoa = false;
                    phien.NgaySua = DateTime.UtcNow;
                    phien.MaDoanhNghiep = doanhNghiep!.Id;
                    phien.MaNhanVien = nhanVien?.Id;
                    phien.MaGiangVien = maGiangVien;
                    phien.MaHoSoUngTuyen = null;
                    phien.ViTriThucTap = null;
                    phien.NgayBatDau = ngayBatDau;
                    phien.NgayKetThuc = ngayKetThuc;
                    phien.TrangThai = TrangThaiPhienOjt.DangThucTap;
                    phien.LyDoNghi = null;
                    phien.NgayNghi = null;
                    phien.GhiChu = $"Khôi phục khi import file {tenFile}";
                    hanhDongPhien = HanhDong.Sua;
                }
                else
                {
                    phien = new PhienOjt
                    {
                        MaDot = dot.Id,
                        MaSinhVien = sinhVien.Id,
                        MaDoanhNghiep = doanhNghiep!.Id,
                        MaNhanVien = nhanVien?.Id,
                        MaGiangVien = maGiangVien,
                        NgayBatDau = ngayBatDau,
                        NgayKetThuc = ngayKetThuc,
                        TrangThai = TrangThaiPhienOjt.DangThucTap,
                        GhiChu = $"Import từ file {tenFile}"
                    };
                    _db.PhienOjts.Add(phien);
                }

                _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                    hanhDongPhien, TenBang.PhienOjt, phien.Id,
                    moTa: "Import phiên thực tập từ Excel",
                    giaTriMoi: new
                    {
                        phien.MaDot,
                        phien.MaSinhVien,
                        phien.MaDoanhNghiep,
                        phien.MaNhanVien,
                        phien.MaGiangVien,
                        phien.NgayBatDau,
                        phien.NgayKetThuc,
                        phien.TrangThai
                    },
                    maNguoiDung: _currentUser.MaNguoiDung,
                    ip: _currentUser.IpAddress));

                await _db.SaveChangesAsync(cancellationToken);

                // Chỉ cập nhật bộ nhớ đệm sau khi ghi thành công để dòng lỗi không làm bẩn dòng sau.
                if (taoTaiKhoan)
                {
                    sinhViens[mssv] = sinhVien;
                    emailsDaCo.Add(nguoiDungMoi!.Email);
                    ketQua.TaiKhoanMoi++;
                }

                if (taoDoanhNghiep)
                {
                    doanhNghiepTheoTen.TryAdd(ChuanHoaTen(doanhNghiep!.TenDoanhNghiep), doanhNghiep);
                    doanhNghiepTheoTenNgan.TryAdd(ChuanHoaTenNgan(doanhNghiep.TenDoanhNghiep), doanhNghiep);
                    ketQua.DoanhNghiepMoi++;
                }

                if (taoNhanVien && nhanVien?.NguoiDung is { } nguoiDungMentor)
                {
                    nhanVienTheoEmail.TryAdd(
                        (nhanVien.MaDoanhNghiep, nguoiDungMentor.Email.Trim().ToLowerInvariant()), nhanVien);
                    nhanVienTheoTen.TryAdd(
                        (nhanVien.MaDoanhNghiep, ChuanHoaTen(nguoiDungMentor.HoTen)), nhanVien);
                    emailsDaCo.Add(nguoiDungMentor.Email);
                    ketQua.NhanVienMoi++;
                }

                phienTheoSinhVien[sinhVien.Id] = phien;
                if (maGiangVien is not null)
                    soSvTheoGiangVien[maGiangVien] = soSvTheoGiangVien.GetValueOrDefault(maGiangVien) + 1;

                ketQua.ThanhCong++;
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

        var lanImport = new LanImport
        {
            TenFile = tenFile,
            LoaiDuLieu = "phien_ojt",
            TongSoDong = ketQua.TongSoDong,
            ThanhCong = ketQua.ThanhCong,
            ThatBai = ketQua.ThatBai,
            NguoiThucHien = _currentUser.MaNguoiDung,
            NgayThucHien = DateTime.UtcNow
        };

        _db.LanImports.Add(lanImport);
        _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
            HanhDong.Them, TenBang.LanImport, lanImport.Id,
            moTa: $"Import phiên thực tập từ file {tenFile}",
            giaTriMoi: new
            {
                lanImport.TenFile,
                ketQua.TongSoDong,
                ketQua.ThanhCong,
                ketQua.ThatBai,
                ketQua.BoQua,
                ketQua.TaiKhoanMoi,
                ketQua.DoanhNghiepMoi
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress));

        await _db.SaveChangesAsync(cancellationToken);

        ketQua.MaLanImport = lanImport.Id;
        return ketQua;
    }

    public async Task<PhienOjtResponse> SuaAsync(string maPhien, SuaPhienOjtRequest request, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts
            .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (phien.TrangThai != TrangThaiPhienOjt.DangThucTap)
            throw AppException.Conflict("Chỉ sửa được phiên đang thực tập.");

        var dn = await _db.DoanhNghieps.LayDoanhNghiepHoacNemAsync(request.MaDoanhNghiep, cancellationToken);
        var maNhanVien = await KiemTraNhanVienAsync(request.MaNhanVien, dn.Id, cancellationToken);
        var maGiangVien = await KiemTraGiangVienAsync(request.MaGiangVien, phien.MaDot, phien.Id, cancellationToken);

        var truoc = new
        {
            phien.MaDoanhNghiep,
            phien.MaNhanVien,
            phien.MaGiangVien,
            phien.ViTriThucTap,
            phien.NgayBatDau,
            phien.NgayKetThuc
        };

        phien.MaDoanhNghiep = dn.Id;
        phien.MaNhanVien = maNhanVien;
        phien.MaGiangVien = maGiangVien;
        phien.ViTriThucTap = request.ViTriThucTap?.Trim();
        phien.NgayBatDau = request.NgayBatDau;
        phien.NgayKetThuc = request.NgayKetThuc;
        phien.GhiChu = request.GhiChu;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.PhienOjt, phien.Id,
            moTa: "Cập nhật phiên thực tập",
            giaTriCu: truoc,
            giaTriMoi: new { phien.MaDoanhNghiep, phien.MaNhanVien, phien.MaGiangVien, phien.ViTriThucTap },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(phien.Id, cancellationToken);
    }

    public async Task<PhienOjtResponse> DoiTrangThaiAsync(string maPhien, DoiTrangThaiPhienRequest request, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts
            .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (phien.TrangThai == request.TrangThai)
            throw AppException.Conflict("Phiên thực tập đã ở trạng thái này.");

        if (!TrangThaiPhienOjt.ChuyenDuoc(phien.TrangThai, request.TrangThai))
            throw AppException.Conflict($"Không thể chuyển từ {phien.TrangThai} sang {request.TrangThai}.");

        var canLyDo = request.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung;
        if (canLyDo && string.IsNullOrWhiteSpace(request.LyDoNghi))
        {
            throw new AppException(
                "Phải ghi lý do khi rút hoặc ngừng thực tập.",
                422,
                new Dictionary<string, string[]> { ["lyDoNghi"] = new[] { "Lý do không được để trống." } });
        }

        var truoc = phien.TrangThai;

        phien.TrangThai = request.TrangThai;

        if (canLyDo)
        {
            phien.LyDoNghi = request.LyDoNghi!.Trim();
            phien.NgayNghi = request.NgayNghi ?? DateOnly.FromDateTime(DateTime.UtcNow);
        }
        else
        {
            // Quay lại thực tập hoặc kết thúc → xoá thông tin nghỉ của lần trước
            phien.LyDoNghi = null;
            phien.NgayNghi = null;
        }

        phien.NguoiXacNhan = _currentUser.MaNguoiDung;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.PhienOjt, phien.Id,
            moTa: "Đổi trạng thái phiên thực tập",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { phien.TrangThai, phien.LyDoNghi, phien.NgayNghi },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(phien.Id, cancellationToken);
    }

    // Vai trò thao tác đặt phiên chính: Trưởng bộ môn/Admin kể cả kiêm nhiệm qua CacVaiTro.
    private string? VaiTroDatPhienChinh => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    public async Task<PhienOjtResponse> DatPhienChinhAsync(string maPhien, CancellationToken cancellationToken = default)
    {
        if (VaiTroDatPhienChinh is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được đặt phiên chính.");

        var phien = await _db.PhienOjts
            .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (phien.LaPhienChinh)
            throw AppException.Conflict("Phiên này đã là phiên chính.");

        // Phiên chính hiện tại của SV trong đợt (nếu còn) phải đã Rut/Ngung mới được thay thế.
        var phienChinhHienTai = await _db.PhienOjts
            .FirstOrDefaultAsync(p => p.MaSinhVien == phien.MaSinhVien
                                     && p.MaDot == phien.MaDot
                                     && p.LaPhienChinh,
                cancellationToken);

        if (phienChinhHienTai is not null
            && phienChinhHienTai.TrangThai is not (TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung))
        {
            throw AppException.Conflict(
                "Phiên chính hiện tại chưa rút/ngừng — chỉ đặt được phiên chính mới khi phiên cũ đã rút hoặc ngừng.");
        }

        var now = DateTime.UtcNow;

        // Partial unique (ma_sinh_vien, ma_dot) WHERE la_phien_chinh được PostgreSQL kiểm tra NGAY
        // sau từng statement: phải hạ phiên chính cũ xuống phụ và LƯU trước, rồi mới nâng phiên đích —
        // cả hai bước + audit bọc trong một transaction tường minh (pattern MoTransactionAsync của UngTuyenService).
        IDbContextTransaction? tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            if (phienChinhHienTai is not null)
            {
                phienChinhHienTai.LaPhienChinh = false;
                phienChinhHienTai.NgaySua = now;
                await _db.SaveChangesAsync(cancellationToken);
            }

            phien.LaPhienChinh = true;
            phien.NgaySua = now;
            await _db.SaveChangesAsync(cancellationToken);

            // Audit nằm trong cùng transaction: rollback sẽ kéo theo cả dòng audit (toàn vẹn).
            await _audit.GhiAsync(
                HanhDong.Sua, TenBang.PhienOjt, phien.Id,
                moTa: "Đặt phiên thực tập làm phiên chính",
                giaTriCu: new { LaPhienChinh = false, MaPhienChinhCu = phienChinhHienTai?.Id },
                giaTriMoi: new
                {
                    LaPhienChinh = true,
                    phien.MaDot,
                    phien.MaSinhVien,
                    VaiTroChinh = _currentUser.VaiTro,
                    VaiTroThaoTac = VaiTroDatPhienChinh
                },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);

            // Race promote đồng thời / dữ liệu vừa đổi: DB chặn bằng partial unique → trả 409 thay vì 500.
            throw AppException.Conflict(
                "Phiên chính của sinh viên trong đợt vừa thay đổi, vui lòng tải lại danh sách.");
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (tx is not null) await tx.DisposeAsync();
        }

        return await ChiTietAsync(phien.Id, cancellationToken);
    }

    public async Task XoaAsync(string maPhien, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts
            .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var soNhatKy = await _db.NhatKyTuans.CountAsync(n => n.MaPhien == maPhien, cancellationToken);
        if (soNhatKy > 0)
            throw AppException.Conflict($"Phiên đã có {soNhatKy} nhật ký tuần, không thể xoá.");

        var soBaiNop = await _db.BaiNops.CountAsync(b => b.MaPhien == maPhien, cancellationToken);
        if (soBaiNop > 0)
            throw AppException.Conflict($"Phiên đã có {soBaiNop} bài nộp, không thể xoá.");

        phien.DaXoa = true;
        phien.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.PhienOjt, phien.Id,
            moTa: "Xoá mềm phiên thực tập",
            giaTriCu: new { phien.MaDot, phien.MaSinhVien, phien.MaDoanhNghiep },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -----------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -----------------------------------------------------------------------

    /// <summary>Lọc dữ liệu theo vai trò; truy cập chéo trả 404 ở tầng chi tiết.</summary>
    private async Task<IQueryable<PhienOjt>> ApDungDataScopeAsync(IQueryable<PhienOjt> q, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await _db.SinhViens.AsNoTracking()
                .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            return maSv is null ? q.Where(_ => false) : q.Where(p => p.MaSinhVien == maSv);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await _db.GiangViens.AsNoTracking()
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken);

            return maGv is null ? q.Where(_ => false) : q.Where(p => p.MaGiangVien == maGv);
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null)
                return q.Where(_ => false);

            // Mentor chỉ thấy phiên mình phụ trách; HR/CaHai thấy toàn bộ phiên của doanh nghiệp.
            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                return q.Where(p => p.MaNhanVien == nhanVien.Id);

            return q.Where(p => p.MaDoanhNghiep == nhanVien.MaDoanhNghiep);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await _db.SinhViens.AsNoTracking()
                .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (maSv != phien.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy phiên thực tập.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await _db.GiangViens.AsNoTracking()
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (maGv is null || maGv != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy phiên thực tập.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy phiên thực tập.");

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo) && phien.MaNhanVien != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy phiên thực tập.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    private async Task<string?> KiemTraNhanVienAsync(string? maNhanVien, string maDoanhNghiep, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maNhanVien)) return null;

        var nhanVien = await _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == maNhanVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhân viên doanh nghiệp.");

        if (nhanVien.MaDoanhNghiep != maDoanhNghiep)
        {
            throw new AppException(
                "Nhân viên hướng dẫn không thuộc doanh nghiệp đã chọn.",
                422,
                new Dictionary<string, string[]> { ["maNhanVien"] = new[] { "Nhân viên không thuộc doanh nghiệp." } });
        }

        if (!VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo))
        {
            throw new AppException(
                "Nhân viên được chọn không phải mentor.",
                422,
                new Dictionary<string, string[]> { ["maNhanVien"] = new[] { "Chỉ nhân viên có loại Mentor hoặc CaHai mới được gán làm mentor." } });
        }

        return nhanVien.Id;
    }

    /// <summary>Kiểm tra GV tồn tại và chưa vượt 15 SV/đợt.</summary>
    private async Task<string?> KiemTraGiangVienAsync(
        string? maGiangVien,
        string maDot,
        string? maPhienDangSua,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maGiangVien)) return null;

        var giangVien = await _db.GiangViens.AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == maGiangVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy giảng viên.");

        var toiDa = giangVien.SoSinhVienToiDa is > 0
            ? Math.Min(giangVien.SoSinhVienToiDa.Value, GioiHanP3.SoSinhVienToiDaCuaGiangVien)
            : GioiHanP3.SoSinhVienToiDaCuaGiangVien;

        var dangHuongDan = await _db.PhienOjts.AsNoTracking()
            .CountAsync(p => p.MaGiangVien == giangVien.Id
                             && p.MaDot == maDot
                             && p.Id != maPhienDangSua
                             && (p.TrangThai == TrangThaiPhienOjt.DangThucTap
                                 || p.TrangThai == TrangThaiPhienOjt.BaoLuu
                                 || p.TrangThai == TrangThaiPhienOjt.Ngung),
                cancellationToken);

        if (dangHuongDan >= toiDa)
            throw AppException.Conflict($"Giảng viên đã hướng dẫn {dangHuongDan}/{toiDa} sinh viên trong đợt này.");

        return giangVien.Id;
    }

    private async Task KiemTraHoSoAsync(string maHoSo, string maSinhVien, string maDoanhNghiep, CancellationToken cancellationToken)
    {
        var hoSo = await _db.HoSoUngTuyens.AsNoTracking()
            .Include(h => h.BaiTuyenDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        if (hoSo.MaSinhVien != maSinhVien
            || hoSo.BaiTuyenDung is null
            || hoSo.BaiTuyenDung.MaDoanhNghiep != maDoanhNghiep)
        {
            throw new AppException(
                "Hồ sơ ứng tuyển không khớp sinh viên hoặc doanh nghiệp.",
                422,
                new Dictionary<string, string[]> { ["maHoSoUngTuyen"] = new[] { "Hồ sơ không khớp." } });
        }
    }

    /// <summary>Giáo vụ cấp tài khoản trong lần import → lưu vết người cấp.</summary>
    private async Task<string?> LayMaGiaoVuCapAsync(CancellationToken cancellationToken)
    {
        if (_currentUser.VaiTro != VaiTro.GiaoVu) return null;

        return await _db.GiaoVus.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => g.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private static string? KiemTraGiangVienMacDinh(List<GiangVien> giangViens, string? maGiangVien)
    {
        if (string.IsNullOrWhiteSpace(maGiangVien)) return null;

        var giangVien = giangViens.FirstOrDefault(g => g.Id == maGiangVien)
            ?? throw new AppException(
                "Không tìm thấy giảng viên mặc định.",
                422,
                new Dictionary<string, string[]> { ["maGiangVienMacDinh"] = new[] { "Giảng viên không tồn tại." } });

        return giangVien.Id;
    }

    private static string? KiemTraDoanhNghiepMacDinh(List<DoanhNghiep> doanhNghieps, string? maDoanhNghiep)
    {
        if (string.IsNullOrWhiteSpace(maDoanhNghiep)) return null;

        var doanhNghiep = doanhNghieps.FirstOrDefault(d => d.Id == maDoanhNghiep)
            ?? throw new AppException(
                "Không tìm thấy doanh nghiệp mặc định.",
                422,
                new Dictionary<string, string[]> { ["maDoanhNghiepMacDinh"] = new[] { "Doanh nghiệp không tồn tại." } });

        return doanhNghiep.Id;
    }

    /// <summary>
    /// Đọc khoảng thời gian thực tập dạng 13/10/2025-12/01/2026 (chấp nhận dấu / hoặc -,
    /// các dấu nối – — → và chữ "đến"). Bỏ trống thì lấy khung đợt (NgayBatDau/NgayKetThuc)
    /// để phiên không sinh ra ngày null — đợt không có thời gian thực tập chung cho mọi SV.
    /// </summary>
    private static (DateOnly? BatDau, DateOnly? KetThuc) DocThoiGianThucTap(string? value, DotOjt dot)
    {
        if (string.IsNullOrWhiteSpace(value))
            return (dot.NgayBatDau, dot.NgayKetThuc);

        var text = value.Trim();
        var match = Regex.Match(
            text,
            @"(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s*(?:-|–|—|→|den|đến|to|tới)\s*(\d{1,2})[/-](\d{1,2})[/-](\d{4})",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            // Một số file tách hai ngày bằng khoảng trắng thay vì dấu gạch.
            match = Regex.Match(
                text,
                @"(\d{1,2})[/-](\d{1,2})[/-](\d{4})\s+(\d{1,2})[/-](\d{1,2})[/-](\d{4})");
        }

        if (!match.Success)
            throw new InvalidOperationException(
                $"Thời gian thực tập \"{text}\" không đúng định dạng dd/MM/yyyy-dd/MM/yyyy.");

        static DateOnly DocNgay(string ngay, string thang, string nam)
        {
            if (!int.TryParse(ngay, out var d) || !int.TryParse(thang, out var m) || !int.TryParse(nam, out var y))
                throw new InvalidOperationException("Ngày thực tập không hợp lệ.");

            try
            {
                return new DateOnly(y, m, d);
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new InvalidOperationException($"Ngày {d}/{m}/{y} không hợp lệ.");
            }
        }

        return (
            DocNgay(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value),
            DocNgay(match.Groups[4].Value, match.Groups[5].Value, match.Groups[6].Value));
    }

    /// <summary>Bỏ dấu, viết thường, bỏ ký tự không phải chữ/số để so khớp tên doanh nghiệp.</summary>
    private static string ChuanHoaTen(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var khongDau = new string(value.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray())
            .Replace('đ', 'd')
            .Replace('Đ', 'D')
            .ToLowerInvariant();

        return new string(khongDau.Where(char.IsLetterOrDigit).ToArray());
    }

    private static readonly string[] TienToPhapNhan =
    {
        "congtytnhh", "congtycopphan", "congtycp", "congty", "cty", "tnhh", "copphan", "cp"
    };

    /// <summary>Tên rút gọn bỏ tiền tố loại hình (Công ty TNHH, Công ty CP…) để khớp linh hoạt hơn.</summary>
    private static string ChuanHoaTenNgan(string value)
    {
        var chuan = ChuanHoaTen(value);

        foreach (var tienTo in TienToPhapNhan)
        {
            if (chuan.StartsWith(tienTo, StringComparison.Ordinal) && chuan.Length > tienTo.Length + 3)
                return chuan[tienTo.Length..];
        }

        return chuan;
    }

    /// <summary>MST tạm 15 ký tự (đúng giới hạn cột ma_so_thue) cho doanh nghiệp tạo từ Excel.</summary>
    private static string TaoMaSoThueTam(HashSet<string> daDung)
    {
        for (var i = 0; i < 20; i++)
        {
            var ma = "TAM" + Guid.NewGuid().ToString("N")[..12];
            if (daDung.Add(ma)) return ma;
        }

        throw new InvalidOperationException("Không sinh được mã số thuế tạm cho doanh nghiệp mới.");
    }

    /// <summary>Khớp giảng viên theo mã GV, email hoặc họ tên (bỏ dấu); cùng tên thì bắt buộc nhập mã/email.</summary>
    private static GiangVien? TimGiangVien(List<GiangVien> giangViens, string nhap)
    {
        var theoMa = giangViens.FirstOrDefault(g =>
            string.Equals(g.MaSoGiangVien, nhap, StringComparison.OrdinalIgnoreCase));
        if (theoMa is not null) return theoMa;

        var theoEmail = giangViens.FirstOrDefault(g =>
            string.Equals(g.NguoiDung?.Email, nhap, StringComparison.OrdinalIgnoreCase));
        if (theoEmail is not null) return theoEmail;

        var chuan = ChuanHoaTen(nhap);
        var cungTen = giangViens
            .Where(g => ChuanHoaTen(g.NguoiDung?.HoTen ?? string.Empty) == chuan)
            .ToList();

        if (cungTen.Count > 1)
            throw new InvalidOperationException(
                $"Có {cungTen.Count} giảng viên cùng tên \"{nhap}\" — hãy nhập mã GV hoặc email.");

        return cungTen.FirstOrDefault();
    }

    private static PhienOjtResponse Map(PhienOjt p, int soNhatKy, int soBaiNop, int soNhatKyDaDuyet = 0, int soNhatKyChoDuyet = 0) => new()
    {
        MaPhien = p.Id,
        MaDot = p.MaDot,
        TenDot = p.DotOjt?.TenDot,
        MaSinhVien = p.MaSinhVien,
        MaSoSinhVien = p.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = p.SinhVien?.NguoiDung?.HoTen,
        EmailSinhVien = p.SinhVien?.NguoiDung?.Email,
        Lop = p.SinhVien?.Lop,
        NganhHoc = p.SinhVien?.NganhHoc,
        MaDoanhNghiep = p.MaDoanhNghiep,
        TenDoanhNghiep = p.DoanhNghiep?.TenDoanhNghiep,
        MaNhanVien = p.MaNhanVien,
        TenNhanVien = p.NhanVien?.NguoiDung?.HoTen,
        MaGiangVien = p.MaGiangVien,
        TenGiangVien = p.GiangVien?.NguoiDung?.HoTen,
        MaHoSoUngTuyen = p.MaHoSoUngTuyen,
        ViTriThucTap = p.ViTriThucTap,
        NgayBatDau = p.NgayBatDau,
        NgayKetThuc = p.NgayKetThuc,
        TrangThai = p.TrangThai,
        LaPhienChinh = p.LaPhienChinh,
        LyDoNghi = p.LyDoNghi,
        NgayNghi = p.NgayNghi,
        GhiChu = p.GhiChu,
        SoNhatKy = soNhatKy,
        SoBaiNop = soBaiNop,
        SoNhatKyDaDuyet = soNhatKyDaDuyet,
        SoNhatKyChoDuyet = soNhatKyChoDuyet,
        NgayTao = p.NgayTao
    };
}

/// <summary>Truy vấn doanh nghiệp dùng chung trong P3 (tách khỏi service để tránh lặp).</summary>
internal static class DoanhNghiepQueryExtensions
{
    public static async Task<DoanhNghiep> LayDoanhNghiepHoacNemAsync(
        this DbSet<DoanhNghiep> set,
        string maDoanhNghiep,
        CancellationToken cancellationToken)
    {
        return await set.AsNoTracking().FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
               ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp.");
    }
}
