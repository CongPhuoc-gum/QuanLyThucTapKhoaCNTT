using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Phiếu doanh nghiệp chấm quá trình thực tập (P4.2): mentor của đúng doanh nghiệp/phiên chấm theo
/// rubric loại <c>DN</c>; giáo vụ xác nhận; sửa/xoá bị chặn khi đã xác nhận hoặc điểm đã khóa.
/// </summary>
public class DanhGiaThucTapService : IDanhGiaThucTapService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public DanhGiaThucTapService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<DanhGiaThucTapResponse>> DanhSachAsync(
        DanhGiaQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(IncludeDayDu(_db.DanhGiaThucTaps.AsNoTracking()), cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(x => x.PhienOjt!.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.MaPhien))
            q = q.Where(x => x.MaPhien == query.MaPhien);

        if (!string.IsNullOrWhiteSpace(query.MaBoRubric))
            q = q.Where(x => x.MaBoRubric == query.MaBoRubric);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(x => x.TrangThai == query.TrangThai);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(x => x.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DanhGiaThucTapResponse>
        {
            Items = items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DanhGiaThucTapResponse> ChiTietAsync(string maDanhGia, CancellationToken cancellationToken = default)
    {
        var dg = await IncludeDayDu(_db.DanhGiaThucTaps.AsNoTracking())
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

        await KiemTraQuyenXemAsync(dg, cancellationToken);

        return Map(dg);
    }

    // -------------------------------------------------------------------
    // Mentor chấm điểm
    // -------------------------------------------------------------------
    public async Task<DanhGiaThucTapResponse> ChamAsync(
        ChamDiemRequest request, CancellationToken cancellationToken = default)
    {
        var nhanVien = await YeuCauMentorAsync(cancellationToken);

        var phien = await _db.PhienOjts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.MaPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        KiemTraMentorCuaPhien(phien, nhanVien);
        KiemTraPhienChoPhepCham(phien);

        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);
        await TinhLaiDiemHelper.LayDotVaKiemTraHanNhapDiemAsync(_db, phien.MaDot, cancellationToken);

        var (bo, diem) = await DanhGiaHelper.KiemTraRubricAsync(
            _db, request.MaBoRubric, phien.MaDot, LoaiRubric.DoanhNghiep, request.DiemChiTiet, cancellationToken);

        var daCo = await _db.DanhGiaThucTaps.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.MaPhien == phien.Id, cancellationToken);

        if (daCo is not null && !daCo.DaXoa)
            throw AppException.Conflict("Phiên thực tập đã được doanh nghiệp chấm điểm.");

        var moiTao = daCo is null;
        var dg = daCo ?? new DanhGiaThucTap { MaPhien = phien.Id };

        dg.MaBoRubric = bo.Id;
        dg.MaNhanVienCham = nhanVien.Id;
        dg.DiemChiTiet = DanhGiaHelper.GhiDiemJson(diem);
        dg.DiemTong = ChamDiemRubric.TinhDiemTong(diem);
        dg.NhanXet = string.IsNullOrWhiteSpace(request.NhanXet) ? null : request.NhanXet.Trim();
        dg.TrangThai = TrangThaiDanhGia.DaCham;
        dg.NgayCham = DateTime.UtcNow;
        dg.DaXoa = false;
        dg.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.DanhGiaThucTaps.Add(dg);

        // Đợt 3A: tính lại điểm tổng theo trọng số động trong CÙNG lần lưu với phiếu vừa chấm.
        await TinhLaiDiemHelper.TinhLaiChoPhienAsync(_db, phien.MaDot, phien.MaSinhVien, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DanhGiaThucTap, dg.Id,
            moTa: $"Doanh nghiệp chấm điểm thực tập ({dg.DiemTong:0.00}/100)",
            giaTriMoi: new { dg.MaPhien, dg.MaBoRubric, dg.MaNhanVienCham, dg.DiemTong, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(dg.Id, cancellationToken);
    }

    public async Task<DanhGiaThucTapResponse> SuaAsync(
        string maDanhGia, SuaDiemRequest request, CancellationToken cancellationToken = default)
    {
        var nhanVien = await YeuCauMentorAsync(cancellationToken);

        var dg = await _db.DanhGiaThucTaps
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");
        KiemTraMentorCuaPhien(phien, nhanVien);
        KiemTraPhienChoPhepCham(phien);

        if (dg.TrangThai == TrangThaiDanhGia.DaXacNhan)
            throw AppException.Conflict("Phiếu đã được xác nhận, không thể sửa điểm.");

        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);
        await TinhLaiDiemHelper.LayDotVaKiemTraHanNhapDiemAsync(_db, phien.MaDot, cancellationToken);

        var (bo, diem) = await DanhGiaHelper.KiemTraRubricAsync(
            _db, request.MaBoRubric, phien.MaDot, LoaiRubric.DoanhNghiep, request.DiemChiTiet, cancellationToken);

        var truoc = new
        {
            dg.MaBoRubric,
            dg.DiemTong,
            dg.NhanXet,
            dg.TrangThai,
            DiemChiTiet = DanhGiaHelper.DocDiemJson(dg.DiemChiTiet)
        };

        dg.MaBoRubric = bo.Id;
        dg.MaNhanVienCham = nhanVien.Id;
        dg.DiemChiTiet = DanhGiaHelper.GhiDiemJson(diem);
        dg.DiemTong = ChamDiemRubric.TinhDiemTong(diem);
        dg.NhanXet = string.IsNullOrWhiteSpace(request.NhanXet) ? null : request.NhanXet.Trim();
        dg.TrangThai = TrangThaiDanhGia.DaCham;
        dg.NgayCham = DateTime.UtcNow;
        dg.NgaySua = DateTime.UtcNow;

        await TinhLaiDiemHelper.TinhLaiChoPhienAsync(_db, phien.MaDot, phien.MaSinhVien, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DanhGiaThucTap, dg.Id,
            moTa: $"Sửa điểm doanh nghiệp chấm ({dg.DiemTong:0.00}/100)",
            giaTriCu: truoc,
            giaTriMoi: new { dg.MaBoRubric, dg.DiemTong, dg.NhanXet, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(dg.Id, cancellationToken);
    }

    /// <summary>Giáo vụ/Admin xác nhận hoặc bỏ xác nhận phiếu doanh nghiệp.</summary>
    public async Task<DanhGiaThucTapResponse> XacNhanAsync(
        string maDanhGia, XacNhanDanhGiaRequest request, CancellationToken cancellationToken = default)
    {
        // Xác nhận/bỏ xác nhận phiếu: Trưởng bộ môn/Admin (khớp nút bấm R_VAN_HANH trên giao diện).
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.TrungBoMon or VaiTro.Admin))
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được xác nhận phiếu đánh giá.");

        var dg = await _db.DanhGiaThucTaps
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var daKhoa = await _db.DiemTongKets.AsNoTracking().AnyAsync(
            x => x.MaDot == phien.MaDot
                 && x.MaSinhVien == phien.MaSinhVien
                 && x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa,
            cancellationToken);

        if (daKhoa)
            throw AppException.Conflict("Điểm tổng kết đã khóa, không thể thay đổi trạng thái xác nhận.");

        var truoc = dg.TrangThai;

        if (request.XacNhan)
        {
            if (dg.TrangThai == TrangThaiDanhGia.DaXacNhan)
                throw AppException.Conflict("Phiếu đã được xác nhận trước đó.");

            if (dg.TrangThai != TrangThaiDanhGia.DaCham)
                throw AppException.Conflict("Chỉ xác nhận được phiếu đã chấm điểm.");

            dg.TrangThai = TrangThaiDanhGia.DaXacNhan;
        }
        else
        {
            if (dg.TrangThai != TrangThaiDanhGia.DaXacNhan)
                throw AppException.Conflict("Phiếu chưa được xác nhận nên không thể bỏ xác nhận.");

            dg.TrangThai = TrangThaiDanhGia.DaCham;
        }

        dg.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DanhGiaThucTap, dg.Id,
            moTa: request.XacNhan ? "Xác nhận phiếu doanh nghiệp chấm" : "Bỏ xác nhận phiếu doanh nghiệp chấm",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { dg.TrangThai, GhiChu = request.GhiChu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        // Trả phiếu vừa xác nhận trực tiếp (không qua ChiTietAsync): Trưởng bộ môn thuần
        // không có quyền xem chi tiết phiếu theo chốt "lãnh đạo không xem phiếu chấm",
        // nhưng vẫn xác nhận được phiếu trên màn hình vận hành của mình.
        var daTaiLai = await _db.DanhGiaThucTaps.AsNoTracking()
            .Include(x => x.PhienOjt).ThenInclude(p => p!.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DotOjt)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DoanhNghiep)
            .FirstOrDefaultAsync(x => x.Id == dg.Id, cancellationToken);
        return Map(daTaiLai ?? dg);
    }

    public async Task XoaAsync(string maDanhGia, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.TrungBoMon or VaiTro.Admin))
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được xoá phiếu đánh giá.");

        var dg = await _db.DanhGiaThucTaps
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

        if (dg.TrangThai == TrangThaiDanhGia.DaXacNhan)
            throw AppException.Conflict("Phiếu đã được xác nhận, không thể xoá.");

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");
        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);
        await TinhLaiDiemHelper.LayDotVaKiemTraHanNhapDiemAsync(_db, phien.MaDot, cancellationToken);

        dg.DaXoa = true;
        dg.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.DanhGiaThucTap, dg.Id,
            moTa: "Xoá mềm phiếu doanh nghiệp chấm điểm thực tập",
            giaTriCu: new { dg.MaPhien, dg.MaBoRubric, dg.DiemTong, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------
    private static IQueryable<DanhGiaThucTap> IncludeDayDu(IQueryable<DanhGiaThucTap> q)
        => q.Include(x => x.PhienOjt).ThenInclude(p => p!.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DotOjt)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DoanhNghiep)
            .Include(x => x.BoRubric)
            .Include(x => x.NhanVienCham).ThenInclude(n => n!.NguoiDung);

    private async Task<IQueryable<DanhGiaThucTap>> ApDungDataScopeAsync(
        IQueryable<DanhGiaThucTap> q, CancellationToken cancellationToken)
    {
        if (DanhGiaHelper.LaXemToanBoPhieu(_currentUser)) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maSv is null ? q.Where(_ => false) : q.Where(x => x.PhienOjt!.MaSinhVien == maSv);
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await DanhGiaHelper.LayNhanVienCuaToiAsync(_db, _currentUser, cancellationToken);
            if (nhanVien is null)
                return q.Where(_ => false);

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                return q.Where(x => x.PhienOjt!.MaNhanVien == nhanVien.Id);

            return q.Where(x => x.PhienOjt!.MaDoanhNghiep == nhanVien.MaDoanhNghiep);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maGv is null ? q.Where(_ => false) : q.Where(x => x.PhienOjt!.MaGiangVien == maGv);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(DanhGiaThucTap dg, CancellationToken cancellationToken)
    {
        if (DanhGiaHelper.LaXemToanBoPhieu(_currentUser)) return;

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await DanhGiaHelper.LayNhanVienCuaToiAsync(_db, _currentUser, cancellationToken);
            if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo) && phien.MaNhanVien != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            if (await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy phiếu đánh giá thực tập.");
    }

    private async Task<NhanVienDn> YeuCauMentorAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.NhanVienDN))
            throw AppException.Forbidden("Chỉ nhân viên doanh nghiệp được chấm điểm thực tập.");

        return await _db.NhanVienDns.AsNoTracking()
                   .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken)
               ?? throw AppException.NotFound("Không tìm thấy thông tin nhân viên doanh nghiệp.");
    }

    /// <summary>Chỉ mentor (hoặc CaHai) của đúng doanh nghiệp mới được chấm điểm quá trình.</summary>
    private static void KiemTraMentorCuaPhien(PhienOjt phien, NhanVienDn nhanVien)
    {
        if (phien.MaDoanhNghiep != nhanVien.MaDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (!VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ mentor của doanh nghiệp được chấm điểm quá trình.");

        if (!string.IsNullOrWhiteSpace(phien.MaNhanVien) && phien.MaNhanVien != nhanVien.Id)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    private static void KiemTraPhienChoPhepCham(PhienOjt phien)
    {
        if (phien.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung)
            throw AppException.Conflict("Phiên thực tập đã rút/ngừng, không chấm điểm.");
    }

    private async Task KiemTraDiemChuaKhoaAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        var daKhoa = await _db.DiemTongKets.AsNoTracking().AnyAsync(
            x => x.MaDot == phien.MaDot
                 && x.MaSinhVien == phien.MaSinhVien
                 && x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa,
            cancellationToken);

        if (daKhoa)
            throw AppException.Conflict("Điểm tổng kết của sinh viên đã được khóa, không thể chấm/sửa.");
    }

    private static DanhGiaThucTapResponse Map(DanhGiaThucTap dg) => new()
    {
        MaDanhGia = dg.Id,
        MaPhien = dg.MaPhien,
        MaDot = dg.PhienOjt?.MaDot ?? string.Empty,
        TenDot = dg.PhienOjt?.DotOjt?.TenDot,
        MaSinhVien = dg.PhienOjt?.MaSinhVien ?? string.Empty,
        MaSoSinhVien = dg.PhienOjt?.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = dg.PhienOjt?.SinhVien?.NguoiDung?.HoTen,
        TenDoanhNghiep = dg.PhienOjt?.DoanhNghiep?.TenDoanhNghiep,
        MaBoRubric = dg.MaBoRubric,
        TenBoRubric = dg.BoRubric?.TenBo,
        MaNhanVienCham = dg.MaNhanVienCham,
        TenNhanVienCham = dg.NhanVienCham?.NguoiDung?.HoTen,
        DiemChiTiet = DanhGiaHelper.DocDiemJson(dg.DiemChiTiet),
        DiemTong = dg.DiemTong,
        NhanXet = dg.NhanXet,
        TrangThai = dg.TrangThai,
        NgayCham = dg.NgayCham,
        NgayTao = dg.NgayTao,
        NgaySua = dg.NgaySua
    };
}
