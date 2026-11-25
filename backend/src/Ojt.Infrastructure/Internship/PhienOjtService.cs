using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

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

    public PhienOjtService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    public async Task<PagedResult<PhienOjtResponse>> DanhSachAsync(PhienOjtQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.PhienOjts.AsNoTracking(), cancellationToken);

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
                LyDoNghi = p.LyDoNghi,
                NgayNghi = p.NgayNghi,
                GhiChu = p.GhiChu,
                SoNhatKy = _db.NhatKyTuans.Count(n => n.MaPhien == p.Id),
                SoBaiNop = _db.BaiNops.Count(b => b.MaPhien == p.Id),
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
            await _db.BaiNops.CountAsync(b => b.MaPhien == maPhien, cancellationToken));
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

        // UNIQUE (ma_sinh_vien, ma_dot) là ràng buộc toàn phần ở DB → phải tính cả bản ghi đã xoá mềm
        var daCo = await _db.PhienOjts.IgnoreQueryFilters()
            .AnyAsync(p => p.MaSinhVien == sv.Id && p.MaDot == dot.Id, cancellationToken);

        if (daCo)
            throw AppException.Conflict("Sinh viên đã có phiên thực tập trong đợt này.");

        var phien = new PhienOjt
        {
            MaDot = dot.Id,
            MaSinhVien = sv.Id,
            MaDoanhNghiep = dn.Id,
            MaNhanVien = maNhanVien,
            MaGiangVien = maGiangVien,
            MaHoSoUngTuyen = string.IsNullOrWhiteSpace(request.MaHoSoUngTuyen) ? null : request.MaHoSoUngTuyen,
            ViTriThucTap = request.ViTriThucTap?.Trim(),
            NgayBatDau = request.NgayBatDau ?? dot.NgayBatDauThucTap,
            NgayKetThuc = request.NgayKetThuc ?? dot.NgayKetThucThucTap,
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

    private static PhienOjtResponse Map(PhienOjt p, int soNhatKy, int soBaiNop) => new()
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
        LyDoNghi = p.LyDoNghi,
        NgayNghi = p.NgayNghi,
        GhiChu = p.GhiChu,
        SoNhatKy = soNhatKy,
        SoBaiNop = soBaiNop,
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
