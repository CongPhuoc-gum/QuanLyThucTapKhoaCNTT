using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Phiếu giảng viên hướng dẫn chấm sản phẩm/báo cáo (P4.3): chỉ giảng viên phụ trách phiên được chấm,
/// dùng rubric loại <c>GV</c>; giáo vụ xác nhận; sửa/xoá bị chặn khi đã xác nhận hoặc điểm đã khóa.
/// </summary>
public class DanhGiaSanPhamService : IDanhGiaSanPhamService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public DanhGiaSanPhamService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<DanhGiaSanPhamResponse>> DanhSachAsync(
        DanhGiaQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(IncludeDayDu(_db.DanhGiaSanPhams.AsNoTracking()), cancellationToken);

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

        return new PagedResult<DanhGiaSanPhamResponse>
        {
            Items = items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DanhGiaSanPhamResponse> ChiTietAsync(string maDanhGia, CancellationToken cancellationToken = default)
    {
        var dg = await IncludeDayDu(_db.DanhGiaSanPhams.AsNoTracking())
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");

        await KiemTraQuyenXemAsync(dg, cancellationToken);

        return Map(dg);
    }

    // -------------------------------------------------------------------
    // Giảng viên chấm điểm
    // -------------------------------------------------------------------
    public async Task<DanhGiaSanPhamResponse> ChamAsync(
        ChamDiemRequest request, CancellationToken cancellationToken = default)
    {
        var giangVien = await YeuCauGiangVienAsync(cancellationToken);

        var phien = await _db.PhienOjts.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.MaPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        KiemTraGiangVienCuaPhien(phien, giangVien);
        KiemTraPhienChoPhepCham(phien);

        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);
        await TinhLaiDiemHelper.LayDotVaKiemTraHanNhapDiemAsync(_db, phien.MaDot, cancellationToken);

        var (bo, diem) = await DanhGiaHelper.KiemTraRubricAsync(
            _db, request.MaBoRubric, phien.MaDot, LoaiRubric.GiangVien, request.DiemChiTiet, cancellationToken);

        var daCo = await _db.DanhGiaSanPhams.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.MaPhien == phien.Id, cancellationToken);

        if (daCo is not null && !daCo.DaXoa)
            throw AppException.Conflict("Phiên thực tập đã được giảng viên chấm điểm.");

        var moiTao = daCo is null;
        var dg = daCo ?? new DanhGiaSanPham { MaPhien = phien.Id };

        dg.MaBoRubric = bo.Id;
        dg.MaGiangVienCham = giangVien.Id;
        dg.DiemChiTiet = DanhGiaHelper.GhiDiemJson(diem);
        dg.DiemTong = ChamDiemRubric.TinhDiemTong(diem);
        dg.NhanXet = string.IsNullOrWhiteSpace(request.NhanXet) ? null : request.NhanXet.Trim();
        dg.TrangThai = TrangThaiDanhGia.DaCham;
        dg.NgayCham = DateTime.UtcNow;
        dg.DaXoa = false;
        dg.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.DanhGiaSanPhams.Add(dg);

        // Đợt 3A: tính lại điểm tổng theo trọng số động trong CÙNG lần lưu với phiếu vừa chấm.
        await TinhLaiDiemHelper.TinhLaiChoPhienAsync(_db, phien.MaDot, phien.MaSinhVien, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DanhGiaSanPham, dg.Id,
            moTa: $"Giảng viên chấm điểm sản phẩm ({dg.DiemTong:0.00}/100)",
            giaTriMoi: new { dg.MaPhien, dg.MaBoRubric, dg.MaGiangVienCham, dg.DiemTong, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(dg.Id, cancellationToken);
    }

    public async Task<DanhGiaSanPhamResponse> SuaAsync(
        string maDanhGia, SuaDiemRequest request, CancellationToken cancellationToken = default)
    {
        var giangVien = await YeuCauGiangVienAsync(cancellationToken);

        var dg = await _db.DanhGiaSanPhams
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");
        KiemTraGiangVienCuaPhien(phien, giangVien);
        KiemTraPhienChoPhepCham(phien);

        if (dg.TrangThai == TrangThaiDanhGia.DaXacNhan)
            throw AppException.Conflict("Phiếu đã được xác nhận, không thể sửa điểm.");

        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);
        await TinhLaiDiemHelper.LayDotVaKiemTraHanNhapDiemAsync(_db, phien.MaDot, cancellationToken);

        var (bo, diem) = await DanhGiaHelper.KiemTraRubricAsync(
            _db, request.MaBoRubric, phien.MaDot, LoaiRubric.GiangVien, request.DiemChiTiet, cancellationToken);

        var truoc = new
        {
            dg.MaBoRubric,
            dg.DiemTong,
            dg.NhanXet,
            dg.TrangThai,
            DiemChiTiet = DanhGiaHelper.DocDiemJson(dg.DiemChiTiet)
        };

        dg.MaBoRubric = bo.Id;
        dg.MaGiangVienCham = giangVien.Id;
        dg.DiemChiTiet = DanhGiaHelper.GhiDiemJson(diem);
        dg.DiemTong = ChamDiemRubric.TinhDiemTong(diem);
        dg.NhanXet = string.IsNullOrWhiteSpace(request.NhanXet) ? null : request.NhanXet.Trim();
        dg.TrangThai = TrangThaiDanhGia.DaCham;
        dg.NgayCham = DateTime.UtcNow;
        dg.NgaySua = DateTime.UtcNow;

        await TinhLaiDiemHelper.TinhLaiChoPhienAsync(_db, phien.MaDot, phien.MaSinhVien, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DanhGiaSanPham, dg.Id,
            moTa: $"Sửa điểm giảng viên chấm sản phẩm ({dg.DiemTong:0.00}/100)",
            giaTriCu: truoc,
            giaTriMoi: new { dg.MaBoRubric, dg.DiemTong, dg.NhanXet, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(dg.Id, cancellationToken);
    }

    /// <summary>Trưởng bộ môn/Admin xác nhận hoặc bỏ xác nhận phiếu giảng viên.</summary>
    public async Task<DanhGiaSanPhamResponse> XacNhanAsync(
        string maDanhGia, XacNhanDanhGiaRequest request, CancellationToken cancellationToken = default)
    {
        // Xác nhận/bỏ xác nhận phiếu: Trưởng bộ môn/Admin (khớp nút bấm R_VAN_HANH trên giao diện).
        if (!_currentUser.CacVaiTro.Any(v => v is VaiTro.TrungBoMon or VaiTro.Admin))
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được xác nhận phiếu đánh giá.");

        var dg = await _db.DanhGiaSanPhams
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");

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
            HanhDong.Sua, TenBang.DanhGiaSanPham, dg.Id,
            moTa: request.XacNhan ? "Xác nhận phiếu giảng viên chấm" : "Bỏ xác nhận phiếu giảng viên chấm",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { dg.TrangThai, GhiChu = request.GhiChu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        // Trả phiếu vừa xác nhận trực tiếp (không qua ChiTietAsync): Trưởng bộ môn thuần
        // không có quyền xem chi tiết phiếu theo chốt "lãnh đạo không xem phiếu chấm",
        // nhưng vẫn xác nhận được phiếu trên màn hình vận hành của mình.
        var daTaiLai = await _db.DanhGiaSanPhams.AsNoTracking()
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

        var dg = await _db.DanhGiaSanPhams
            .Include(x => x.PhienOjt)
            .FirstOrDefaultAsync(x => x.Id == maDanhGia, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");

        if (dg.TrangThai == TrangThaiDanhGia.DaXacNhan)
            throw AppException.Conflict("Phiếu đã được xác nhận, không thể xoá.");

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");
        await KiemTraDiemChuaKhoaAsync(phien, cancellationToken);

        dg.DaXoa = true;
        dg.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.DanhGiaSanPham, dg.Id,
            moTa: "Xoá mềm phiếu giảng viên chấm điểm sản phẩm",
            giaTriCu: new { dg.MaPhien, dg.MaBoRubric, dg.DiemTong, dg.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------
    private static IQueryable<DanhGiaSanPham> IncludeDayDu(IQueryable<DanhGiaSanPham> q)
        => q.Include(x => x.PhienOjt).ThenInclude(p => p!.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DotOjt)
            .Include(x => x.PhienOjt).ThenInclude(p => p!.DoanhNghiep)
            .Include(x => x.BoRubric)
            .Include(x => x.GiangVienCham).ThenInclude(g => g!.NguoiDung);

    private async Task<IQueryable<DanhGiaSanPham>> ApDungDataScopeAsync(
        IQueryable<DanhGiaSanPham> q, CancellationToken cancellationToken)
    {
        if (DanhGiaHelper.LaXemToanBoPhieu(_currentUser)) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maSv is null ? q.Where(_ => false) : q.Where(x => x.PhienOjt!.MaSinhVien == maSv);
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var maDn = await DanhGiaHelper.LayMaDoanhNghiepCuaToiAsync(_db, _currentUser, cancellationToken);
            return maDn is null ? q.Where(_ => false) : q.Where(x => x.PhienOjt!.MaDoanhNghiep == maDn);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maGv is null ? q.Where(_ => false) : q.Where(x => x.PhienOjt!.MaGiangVien == maGv);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(DanhGiaSanPham dg, CancellationToken cancellationToken)
    {
        if (DanhGiaHelper.LaXemToanBoPhieu(_currentUser)) return;

        var phien = dg.PhienOjt ?? throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            if (await DanhGiaHelper.LayMaDoanhNghiepCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            if (await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy phiếu đánh giá sản phẩm.");
    }

    private async Task<GiangVien> YeuCauGiangVienAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Chỉ giảng viên được chấm điểm sản phẩm.");

        return await _db.GiangViens.AsNoTracking()
                   .FirstOrDefaultAsync(g => g.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken)
               ?? throw AppException.NotFound("Không tìm thấy thông tin giảng viên.");
    }

    private static void KiemTraGiangVienCuaPhien(PhienOjt phien, GiangVien giangVien)
    {
        if (phien.MaGiangVien != giangVien.Id)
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

    private static DanhGiaSanPhamResponse Map(DanhGiaSanPham dg) => new()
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
        MaGiangVienCham = dg.MaGiangVienCham,
        TenGiangVienCham = dg.GiangVienCham?.NguoiDung?.HoTen,
        DiemChiTiet = DanhGiaHelper.DocDiemJson(dg.DiemChiTiet),
        DiemTong = dg.DiemTong,
        NhanXet = dg.NhanXet,
        TrangThai = dg.TrangThai,
        NgayCham = dg.NgayCham,
        NgayTao = dg.NgayTao,
        NgaySua = dg.NgaySua
    };
}
