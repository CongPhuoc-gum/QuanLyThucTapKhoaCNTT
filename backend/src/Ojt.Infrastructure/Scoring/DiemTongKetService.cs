using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Điểm tổng kết P4: giảng viên phụ trách chốt/ghi đè (bắt buộc lý do), giáo vụ khóa – công bố,
/// sinh viên chỉ thấy điểm sau khi khóa; kèm dashboard và xuất CSV UTF-8 BOM.
/// </summary>
public class DiemTongKetService : IDiemTongKetService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;

    public DiemTongKetService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IThongBaoNotifier notifier)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _notifier = notifier;
    }

    private sealed record PhienThongTin(
        string MaPhien, string? MaGiangVien, string? TenGiangVien, string? TenDoanhNghiep);

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<DiemTongKetResponse>> DanhSachAsync(
        DiemTongKetQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.DiemTongKets.AsNoTracking(), cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(x => x.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.MaSinhVien))
            q = q.Where(x => x.MaSinhVien == query.MaSinhVien);

        if (!string.IsNullOrWhiteSpace(query.XepLoai))
            q = q.Where(x => x.XepLoai == query.XepLoai);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiKhoa))
            q = q.Where(x => x.TrangThaiKhoa == query.TrangThaiKhoa);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .Include(x => x.DotOjt)
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.NguoiKhoaNavigation)
            .OrderBy(x => x.MaDot).ThenBy(x => x.MaSinhVien)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var thongTin = await LayThongTinPhienAsync(items, cancellationToken);

        var ketQua = new List<DiemTongKetResponse>(items.Count);
        foreach (var ban in items)
            ketQua.Add(await MapDayDuAsync(ban, thongTin, cancellationToken));

        return new PagedResult<DiemTongKetResponse>
        {
            Items = ketQua,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DiemTongKetResponse> ChiTietAsync(string maDiem, CancellationToken cancellationToken = default)
    {
        var ban = await _db.DiemTongKets.AsNoTracking()
            .Include(x => x.DotOjt)
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.NguoiKhoaNavigation)
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        await KiemTraQuyenXemAsync(ban, cancellationToken);

        var thongTin = await LayThongTinPhienAsync(new List<DiemTongKet> { ban }, cancellationToken);
        return await MapDayDuAsync(ban, thongTin, cancellationToken);
    }

    /// <summary>Sinh viên xem điểm của mình; chỉ trả dữ liệu khi điểm đã được khóa/công bố.</summary>
    public async Task<DiemTongKetResponse> CuaToiAsync(string? maDot, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Chỉ sinh viên sử dụng được chức năng này.");

        var maSv = await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken);
        if (maSv is null)
            throw AppException.NotFound("Không tìm thấy thông tin sinh viên.");

        var q = _db.DiemTongKets.AsNoTracking()
            .Include(x => x.DotOjt)
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(x => x.NguoiKhoaNavigation)
            .Where(x => x.MaSinhVien == maSv && x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa);

        if (!string.IsNullOrWhiteSpace(maDot))
            q = q.Where(x => x.MaDot == maDot);

        var ban = await q.OrderByDescending(x => x.NgayTao).FirstOrDefaultAsync(cancellationToken)
            ?? throw AppException.NotFound("Điểm chưa được công bố.");

        var thongTin = await LayThongTinPhienAsync(new List<DiemTongKet> { ban }, cancellationToken);
        return await MapDayDuAsync(ban, thongTin, cancellationToken);
    }

    // -------------------------------------------------------------------
    // Giảng viên chốt / ghi đè
    // -------------------------------------------------------------------
    public async Task<DiemTongKetResponse> ChotAsync(
        ChotDiemRequest request, CancellationToken cancellationToken = default)
    {
        var phien = await _db.PhienOjts.AsNoTracking()
            .Include(p => p.DotOjt)
            .FirstOrDefaultAsync(p => p.Id == request.MaPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        await KiemTraQuyenChotAsync(phien, cancellationToken);

        var dot = phien.DotOjt ?? await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == phien.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        TinhLaiDiemHelper.KiemTraConHanNhapDiem(dot);

        var rutHoacNgung = phien.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung;

        var dgThucTap = await _db.DanhGiaThucTaps.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaPhien == phien.Id, cancellationToken);

        var dgSanPham = await _db.DanhGiaSanPhams.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaPhien == phien.Id, cancellationToken);

        var daChamThucTap = dgThucTap is not null
                            && dgThucTap.TrangThai is TrangThaiDanhGia.DaCham or TrangThaiDanhGia.DaXacNhan;
        var daChamSanPham = dgSanPham is not null
                            && dgSanPham.TrangThai is TrangThaiDanhGia.DaCham or TrangThaiDanhGia.DaXacNhan;

        if (!rutHoacNgung && (!daChamThucTap || !daChamSanPham))
        {
            var thieu = new List<string>();
            if (!daChamThucTap) thieu.Add("doanh nghiệp chấm quá trình");
            if (!daChamSanPham) thieu.Add("giảng viên chấm sản phẩm");

            throw AppException.Conflict("Chưa đủ điểm để chốt: còn thiếu phiếu " + string.Join(" và ", thieu) + ".");
        }

        var diemThucTap = daChamThucTap ? dgThucTap!.DiemTong : (decimal?)null;
        var diemSanPham = daChamSanPham ? dgSanPham!.DiemTong : (decimal?)null;

        var trongSoDn = (int)dot.TrongSoDiemDoanhNghiep;
        var trongSoGv = (int)dot.TrongSoGiangVien;

        if (trongSoDn + trongSoGv != GioiHanP4.TongTrongSo)
        {
            throw AppException.Conflict(
                $"Trọng số điểm của đợt không hợp lệ (DN {trongSoDn} + GV {trongSoGv} phải bằng 100).");
        }

        var ban = await _db.DiemTongKets.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.MaSinhVien == phien.MaSinhVien && x.MaDot == phien.MaDot, cancellationToken);

        if (ban is not null && !ban.DaXoa && ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết đã được khóa, không thể chốt lại.");

        var moiTao = ban is null;
        ban ??= new DiemTongKet { MaDot = phien.MaDot, MaSinhVien = phien.MaSinhVien };

        var truoc = moiTao
            ? null
            : new
            {
                ban.DiemThucTap,
                ban.DiemSanPham,
                ban.TrongSoDoanhNghiep,
                ban.TrongSoGiangVien,
                ban.DiemTongDieuChinh,
                ban.XepLoai,
                ban.TrangThaiKhoa
            };

        ban.DiemThucTap = diemThucTap;
        ban.DiemSanPham = diemSanPham;
        ban.TrongSoDoanhNghiep = (short)trongSoDn;
        ban.TrongSoGiangVien = (short)trongSoGv;
        ban.DaXoa = false;
        ban.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.DiemTongKets.Add(ban);

        // Tính lại theo trọng số động (đợt không có cấu hình → fallback snapshot 2 đầu điểm như cũ).
        await TinhLaiDiemTongKetAsync(ban, dot, cancellationToken);
        var diemTuDong = ban.DiemTong;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            moiTao ? HanhDong.Them : HanhDong.Sua, TenBang.DiemTongKet, ban.Id,
            moTa: moiTao
                ? $"Chốt điểm tổng kết ({ban.XepLoai})"
                : $"Chốt lại điểm tổng kết ({ban.XepLoai})",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                ban.MaDot,
                ban.MaSinhVien,
                ban.DiemThucTap,
                ban.DiemSanPham,
                ban.TrongSoDoanhNghiep,
                ban.TrongSoGiangVien,
                DiemTongTuDong = diemTuDong,
                ban.DiemTongDieuChinh,
                ban.XepLoai
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(ban.Id, cancellationToken);
    }

    public async Task<DiemTongKetResponse> DieuChinhAsync(
        string maDiem, DieuChinhDiemRequest request, CancellationToken cancellationToken = default)
    {
        var ban = await _db.DiemTongKets
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        var phien = await LayPhienAsync(ban.MaDot, ban.MaSinhVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        await KiemTraQuyenChotAsync(phien, cancellationToken);

        if (ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết đã được khóa, không thể điều chỉnh.");

        if (request.DiemTongDieuChinh.HasValue && string.IsNullOrWhiteSpace(request.LyDoSuaDiem))
            throw DanhGiaHelper.Loi422("lyDoSuaDiem", "Phải ghi lý do khi điều chỉnh điểm tổng kết.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == ban.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");
        TinhLaiDiemHelper.KiemTraConHanNhapDiem(dot);

        var truoc = new { ban.DiemTongDieuChinh, ban.XepLoai, ban.LyDoSuaDiem };

        ban.DiemTongDieuChinh = request.DiemTongDieuChinh;
        ban.LyDoSuaDiem = string.IsNullOrWhiteSpace(request.LyDoSuaDiem) ? null : request.LyDoSuaDiem.Trim();

        // Tính lại từ trọng số động (gồm cả khi bỏ ghi đè — helper tự suy điểm cuối từ diemTuDong mới).
        await TinhLaiDiemTongKetAsync(ban, dot, cancellationToken);
        ban.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.GhiDe, TenBang.DiemTongKet, ban.Id,
            moTa: request.DiemTongDieuChinh.HasValue
                ? $"Giảng viên điều chỉnh điểm tổng kết thành {request.DiemTongDieuChinh:0.00} ({ban.XepLoai})"
                : "Bỏ điều chỉnh điểm tổng kết",
            giaTriCu: truoc,
            giaTriMoi: new { ban.DiemTongDieuChinh, ban.XepLoai, ban.LyDoSuaDiem },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(ban.Id, cancellationToken);
    }

    // -------------------------------------------------------------------
    // Nhập điểm thành phần tùy chỉnh (Đợt 3A — đường đọc chuẩn bị cho hội đồng 3B)
    // -------------------------------------------------------------------
    public async Task<DiemTongKetResponse> NhapThanhPhanAsync(
        string maDiem,
        string maThanhPhan,
        NhapThanhPhanRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Diem < 0m || request.Diem > 100m)
            throw DanhGiaHelper.Loi422("diem", "Điểm thành phần phải từ 0 đến 100.");

        var ban = await _db.DiemTongKets
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        var thanhPhan = await _db.DotThanhPhanDiems.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == maThanhPhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thành phần điểm.");

        if (thanhPhan.MaDot != ban.MaDot)
            throw Loi422NhapThanhPhan("Thành phần điểm không thuộc đợt của bản ghi điểm này.", "maThanhPhan");

        // Xác định thành phần lõi ĐẦU TIÊN của từng loại (chấm qua phiếu rubric, không nhập trực tiếp).
        var cacThanhPhanCuaDot = await _db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == ban.MaDot)
            .OrderBy(t => t.ThuTu)
            .ThenBy(t => t.TenThanhPhan)
            .ToListAsync(cancellationToken);
        var thanhPhanDauDoanhNghiep = cacThanhPhanCuaDot.FirstOrDefault(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.DoanhNghiep);
        var thanhPhanDauGiangVien = cacThanhPhanCuaDot.FirstOrDefault(t => t.LoaiNguoiCham == LoaiNguoiChamDiem.GiangVienHD);

        if (thanhPhan.Id == thanhPhanDauDoanhNghiep?.Id || thanhPhan.Id == thanhPhanDauGiangVien?.Id)
            throw Loi422NhapThanhPhan("Thành phần lõi đầu tiên chấm qua phiếu rubric, không nhập trực tiếp tại đây.", "maThanhPhan");

        if (thanhPhan.LoaiNguoiCham == LoaiNguoiChamDiem.HoiDong)
            throw Loi422NhapThanhPhan("Dùng chức năng nhập điểm hội đồng.", "maThanhPhan");

        var phienChinh = await LayPhienAsync(ban.MaDot, ban.MaSinhVien, cancellationToken);
        string? vaiTroThaoTac = null;

        switch (thanhPhan.LoaiNguoiCham)
        {
            case LoaiNguoiChamDiem.TruongBoMon:
                vaiTroThaoTac = _currentUser.CacVaiTro
                    .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);
                if (vaiTroThaoTac is null)
                    throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được nhập thành phần điểm của Trưởng bộ môn.");
                break;

            case LoaiNguoiChamDiem.GiangVienHD:
                // Thành phần GVHD thứ 2+: chỉ GVHD phụ trách phiên chính (sai phạm vi → 404 như chốt điểm).
                if (!_currentUser.IsInRole(VaiTro.GiangVien))
                    throw AppException.Forbidden("Chỉ giảng viên hướng dẫn được nhập thành phần điểm này.");
                vaiTroThaoTac = VaiTro.GiangVien;
                var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
                if (maGv is null || phienChinh is null || maGv != phienChinh.MaGiangVien)
                    throw AppException.NotFound("Không tìm thấy phiên thực tập.");
                break;

            case LoaiNguoiChamDiem.DoanhNghiep:
                // Thành phần DN thứ 2+: chỉ mentor/CaHai đúng DN của phiên chính.
                if (!_currentUser.IsInRole(VaiTro.NhanVienDN))
                    throw AppException.Forbidden("Chỉ nhân viên doanh nghiệp được nhập thành phần điểm này.");
                vaiTroThaoTac = VaiTro.NhanVienDN;
                var nhanVien = await DanhGiaHelper.LayNhanVienCuaToiAsync(_db, _currentUser, cancellationToken);
                if (nhanVien is null || phienChinh is null || nhanVien.MaDoanhNghiep != phienChinh.MaDoanhNghiep)
                    throw AppException.NotFound("Không tìm thấy phiên thực tập.");
                if (!VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo))
                    throw AppException.Forbidden("Chỉ mentor của doanh nghiệp được nhập thành phần điểm này.");
                break;

            default:
                throw Loi422NhapThanhPhan("Loại người chấm của thành phần không hợp lệ.", "maThanhPhan");
        }

        if (ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết đã được khóa, không thể nhập thêm điểm thành phần.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == ban.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");
        TinhLaiDiemHelper.KiemTraConHanNhapDiem(dot);

        // Upsert: khôi phục bản ghi đã xoá mềm thay vì insert trùng (UNIQUE toàn phần).
        var diemThanhPhan = await _db.DiemThanhPhans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.MaDiemTongKet == ban.Id && d.MaThanhPhan == thanhPhan.Id, cancellationToken);
        var moiTao = diemThanhPhan is null;
        diemThanhPhan ??= new DiemThanhPhan
        {
            MaDiemTongKet = ban.Id,
            MaThanhPhan = thanhPhan.Id
        };

        var truoc = moiTao ? null : new { diemThanhPhan.Diem, diemThanhPhan.GhiChu };
        diemThanhPhan.Diem = request.Diem;
        diemThanhPhan.GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim();
        diemThanhPhan.MaNguoiNhap = _currentUser.MaNguoiDung;
        diemThanhPhan.DaXoa = false;
        diemThanhPhan.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.DiemThanhPhans.Add(diemThanhPhan);

        // Tính lại điểm tổng trong CÙNG lần lưu.
        await TinhLaiDiemTongKetAsync(ban, dot, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.GhiDe, TenBang.DiemThanhPhan, diemThanhPhan.Id,
            moTa: "Nhập điểm thành phần tùy chỉnh",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                diemThanhPhan.MaDiemTongKet,
                diemThanhPhan.MaThanhPhan,
                diemThanhPhan.Diem,
                diemThanhPhan.GhiChu,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = vaiTroThaoTac
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(ban.Id, cancellationToken);
    }

    private static AppException Loi422NhapThanhPhan(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    // -------------------------------------------------------------------
    // Hội đồng chấm điểm (Đợt 3B): nhập blind 0–10, đủ người mới tính trung bình ×10
    // -------------------------------------------------------------------
    private async Task<(DiemTongKet Ban, DotOjt Dot, HoiDong HoiDong, DotThanhPhanDiem ThanhPhanHoiDong)>
        LayBanVaHoiDongChoNhapDiemAsync(DiemTongKet ban, string maDot,
            CancellationToken cancellationToken, bool trackedBan)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var thanhPhanHoiDong = await _db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == maDot && t.LoaiNguoiCham == LoaiNguoiChamDiem.HoiDong)
            .OrderBy(t => t.ThuTu)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw Loi422NhapThanhPhan("Đợt chưa có thành phần điểm Hội đồng.", "maThanhPhan");

        var hoiDongSv = await _db.HoiDongSinhViens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.MaSinhVien == ban.MaSinhVien && s.MaDot == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hội đồng của sinh viên này.");

        var hoiDong = await _db.HoiDongs.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hoiDongSv.MaHoiDong, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hội đồng của sinh viên này.");

        return (ban, dot, hoiDong, thanhPhanHoiDong);
    }

    private async Task<string> LayMaGiangVienVaKiemTraThanhVienAsync(
        HoiDong hoiDong, CancellationToken cancellationToken)
    {
        var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
        if (maGv is null)
            throw AppException.NotFound("Không tìm thấy hội đồng.");

        var laThanhVien = await _db.HoiDongThanhViens.AnyAsync(
            t => t.MaHoiDong == hoiDong.Id && t.MaGiangVien == maGv, cancellationToken);
        if (!laThanhVien)
            throw AppException.NotFound("Không tìm thấy hội đồng.");

        return maGv;
    }

    private async Task<DiemHoiDongTrangThaiResponse> TaoTrangThaiDiemHoiDongAsync(
        DiemTongKet ban, HoiDong hoiDong, string? maGvCuaToi, bool xemChiTiet,
        CancellationToken cancellationToken)
    {
        var cacThanhVien = await _db.HoiDongThanhViens.AsNoTracking()
            .Include(t => t.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Where(t => t.MaHoiDong == hoiDong.Id)
            .ToListAsync(cancellationToken);

        var cacDiemTuDb = await _db.DiemHoiDongs.AsNoTracking()
            .Include(d => d.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Where(d => d.MaDiemTongKet == ban.Id)
            .ToListAsync(cancellationToken);

        // Phủ điểm đang theo dõi nhưng chưa lưu (GV vừa nhập trong cùng lần lưu này).
        var theoGv = cacDiemTuDb.ToDictionary(d => d.MaGiangVien, StringComparer.Ordinal);
        foreach (var entry in _db.ChangeTracker.Entries<DiemHoiDong>())
        {
            if (entry.Entity.MaDiemTongKet != ban.Id) continue;
            if (entry.Entity.DaXoa || entry.State == EntityState.Deleted)
                theoGv.Remove(entry.Entity.MaGiangVien);
            else
                theoGv[entry.Entity.MaGiangVien] = entry.Entity;
        }

        var cacDiem = theoGv.Values.ToList();

        // Chỉ tính điểm của thành viên hiện hành của hội đồng.
        var cacMaGv = cacThanhVien.Select(t => t.MaGiangVien).ToHashSet(StringComparer.Ordinal);
        var dsCuaThanhVien = cacDiem
            .Where(d => cacMaGv.Contains(d.MaGiangVien))
            .GroupBy(d => d.MaGiangVien)
            .Select(g => g.First())
            .ToList();

        var (daDu, trungBinh100) = HoiDongTinhDiemHelper.TinhTrungBinh(
            cacMaGv,
            cacDiem.Select(d => (d.MaGiangVien, d.Diem)).ToList());

        return new DiemHoiDongTrangThaiResponse
        {
            DiemCuaToi = maGvCuaToi is null
                ? null
                : cacDiem.FirstOrDefault(d => d.MaGiangVien == maGvCuaToi)?.Diem,
            SoDaNhap = dsCuaThanhVien.Count,
            TongThanhVien = cacMaGv.Count,
            DaDu = daDu,
            TrungBinh100 = trungBinh100,
            DanhSachChiTiet = xemChiTiet
                ? dsCuaThanhVien.Select(d => new DiemHoiDongChiTietItem
                    {
                        MaGiangVien = d.MaGiangVien,
                        HoTenGiangVien = d.GiangVien?.NguoiDung.HoTen,
                        Diem = d.Diem
                    })
                    .ToList()
                : null
        };
    }

    public async Task<DiemHoiDongTrangThaiResponse> NhapDiemHoiDongAsync(
        string maDiem,
        NhapDiemHoiDongRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Diem < 0m || request.Diem > 10m)
            throw Loi422NhapThanhPhan("Điểm hội đồng phải từ 0 đến 10.", "diem");

        var ban = await _db.DiemTongKets
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        var (_, dot, hoiDong, thanhPhanHoiDong) =
            await LayBanVaHoiDongChoNhapDiemAsync(ban, ban.MaDot, cancellationToken, trackedBan: true);

        var maGv = await LayMaGiangVienVaKiemTraThanhVienAsync(hoiDong, cancellationToken);

        TinhLaiDiemHelper.KiemTraConHanNhapDiem(dot);

        if (ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết đã được khóa, không thể nhập điểm hội đồng.");

        // Upsert điểm của chính GV này (khôi phục bản ghi đã xoá mềm).
        var diemHoiDong = await _db.DiemHoiDongs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.MaDiemTongKet == ban.Id && d.MaGiangVien == maGv, cancellationToken);
        var moiTao = diemHoiDong is null;
        diemHoiDong ??= new DiemHoiDong
        {
            MaDiemTongKet = ban.Id,
            MaGiangVien = maGv
        };

        var truoc = moiTao ? null : new { diemHoiDong.Diem, diemHoiDong.GhiChu };
        diemHoiDong.Diem = request.Diem;
        diemHoiDong.GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim();
        diemHoiDong.DaXoa = false;
        diemHoiDong.NgaySua = moiTao ? null : DateTime.UtcNow;
        if (moiTao) _db.DiemHoiDongs.Add(diemHoiDong);

        // Đủ mọi thành viên → ghi điểm TB×10 vào diem_thanh_phan; chưa đủ → xoá mềm điểm TB cũ (nếu có).
        var trangThai = await TaoTrangThaiDiemHoiDongAsync(ban, hoiDong, maGv, xemChiTiet: false, cancellationToken);
        var diemThanhPhanHd = await _db.DiemThanhPhans.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.MaDiemTongKet == ban.Id && d.MaThanhPhan == thanhPhanHoiDong.Id,
                cancellationToken);

        if (trangThai.DaDu)
        {
            var moiTaoTp = diemThanhPhanHd is null;
            diemThanhPhanHd ??= new DiemThanhPhan
            {
                MaDiemTongKet = ban.Id,
                MaThanhPhan = thanhPhanHoiDong.Id
            };
            diemThanhPhanHd.Diem = trangThai.TrungBinh100!.Value;
            diemThanhPhanHd.GhiChu = $"Hội đồng ({trangThai.TongThanhVien} thành viên)";
            diemThanhPhanHd.MaNguoiNhap = null;
            diemThanhPhanHd.DaXoa = false;
            diemThanhPhanHd.NgaySua = moiTaoTp ? null : DateTime.UtcNow;
            if (moiTaoTp) _db.DiemThanhPhans.Add(diemThanhPhanHd);
        }
        else if (diemThanhPhanHd is not null && !diemThanhPhanHd.DaXoa)
        {
            diemThanhPhanHd.DaXoa = true;
            diemThanhPhanHd.NgaySua = DateTime.UtcNow;
        }

        await TinhLaiDiemTongKetAsync(ban, dot, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        // Audit chỉ ghi điểm của chính người nhập (không lộ điểm người khác trong audit của người này).
        await _audit.GhiAsync(
            HanhDong.GhiDe, TenBang.DiemHoiDong, diemHoiDong.Id,
            moTa: "Nhập điểm hội đồng (0–10)",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                diemHoiDong.MaDiemTongKet,
                diemHoiDong.MaGiangVien,
                diemHoiDong.Diem,
                diemHoiDong.GhiChu,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTro.GiangVien
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await TaoTrangThaiDiemHoiDongAsync(ban, hoiDong, maGv, xemChiTiet: false, cancellationToken);
    }

    public async Task<DiemHoiDongTrangThaiResponse> XemDiemHoiDongAsync(
        string maDiem,
        CancellationToken cancellationToken = default)
    {
        var ban = await _db.DiemTongKets.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        var (_, _, hoiDong, _) =
            await LayBanVaHoiDongChoNhapDiemAsync(ban, ban.MaDot, cancellationToken, trackedBan: false);

        var laDieuPhoi = _currentUser.CacVaiTro.Any(v =>
            v is VaiTro.TrungBoMon or VaiTro.TrungKhoa or VaiTro.LanhDaoKhoa or VaiTro.Admin);
        if (laDieuPhoi)
        {
            var maGvHint = _currentUser.IsInRole(VaiTro.GiangVien)
                ? await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken)
                : null;
            return await TaoTrangThaiDiemHoiDongAsync(ban, hoiDong, maGvHint, xemChiTiet: true, cancellationToken);
        }

        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Bạn không có quyền xem điểm hội đồng.");

        var maGv = await LayMaGiangVienVaKiemTraThanhVienAsync(hoiDong, cancellationToken);
        return await TaoTrangThaiDiemHoiDongAsync(ban, hoiDong, maGv, xemChiTiet: false, cancellationToken);
    }

    public async Task<ThongKeDiemResponse> ThongKeAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        if (!VaiTro.DuocXemToanBo(_currentUser.CacVaiTro))
            throw AppException.Forbidden("Bạn không có quyền xem thống kê điểm của đợt.");

        await LayDotAsyncChoThongKe(maDot, cancellationToken);

        var cacBan = await _db.DiemTongKets.AsNoTracking()
            .Where(x => x.MaDot == maDot)
            .ToListAsync(cancellationToken);

        var phanBo = XepLoai.TatCa.ToDictionary(x => x, _ => 0, StringComparer.Ordinal);
        var cacDiemCuoiDaKhoa = new List<decimal>();
        var chuaDuDiem = 0;

        foreach (var ban in cacBan)
        {
            var (diemTuDong, _) = await TinhLaiDiemHelper.TinhTuDongAsync(_db, ban, cancellationToken);
            if (ban.DiemTong is null) chuaDuDiem++;

            if (ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            {
                if (!string.IsNullOrWhiteSpace(ban.XepLoai) && phanBo.ContainsKey(ban.XepLoai))
                    phanBo[ban.XepLoai]++;

                var diemCuoi = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
                if (diemCuoi.HasValue)
                    cacDiemCuoiDaKhoa.Add(diemCuoi.Value);
            }
        }

        return new ThongKeDiemResponse
        {
            MaDot = maDot,
            TongSoBanGhi = cacBan.Count,
            DaKhoa = cacBan.Count(x => x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa),
            ChuaKhoa = cacBan.Count(x => x.TrangThaiKhoa != TrangThaiKhoaDiem.DaKhoa),
            ChuaDuDiem = chuaDuDiem,
            DiemTrungBinhCuaDaKhoa = cacDiemCuoiDaKhoa.Count == 0
                ? null
                : Math.Round(cacDiemCuoiDaKhoa.Average(), 2, MidpointRounding.AwayFromZero),
            DiemThapNhat = cacDiemCuoiDaKhoa.Count == 0 ? null : cacDiemCuoiDaKhoa.Min(),
            DiemCaoNhat = cacDiemCuoiDaKhoa.Count == 0 ? null : cacDiemCuoiDaKhoa.Max(),
            PhanBoXepLoai = phanBo
        };
    }

    private async Task LayDotAsyncChoThongKe(string maDot, CancellationToken cancellationToken)
    {
        var coDot = await _db.DotOjts.AsNoTracking()
            .AnyAsync(d => d.Id == maDot, cancellationToken);
        if (!coDot)
            throw AppException.NotFound("Không tìm thấy đợt thực tập.");
    }

    public async Task<XuatDiemResult> XuatExcelAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        var laDuocXuat = VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);
        if (!laDuocXuat)
            throw AppException.Forbidden("Bạn không có quyền xuất Excel điểm của đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var cacBan = await _db.DiemTongKets.AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Where(x => x.MaDot == maDot)
            .ToListAsync(cancellationToken);
        cacBan = cacBan.OrderBy(x => x.SinhVien?.MaSoSinhVien).ToList();

        var cacHang = new List<List<object?>>
        {
            new() { "STT", "MSSV", "Họ tên", "Lớp", "Tên đợt" }
        };
        var cacThanhPhanCot = new List<string>();
        var stt = 0;
        foreach (var ban in cacBan)
        {
            var (diemTuDong, dsThanhPhan) = await TinhLaiDiemHelper.TinhTuDongAsync(_db, ban, cancellationToken);
            if (stt == 0)
            {
                cacThanhPhanCot = dsThanhPhan
                    .Select(t => $"{t.TenThanhPhan} ({t.TrongSo}%)")
                    .ToList();
                cacHang[0].AddRange(cacThanhPhanCot);
                cacHang[0].AddRange(new object?[]
                {
                    "Điểm tự động", "Điểm điều chỉnh", "Điểm cuối cùng", "Xếp loại", "Trạng thái khóa"
                });
            }

            var diemCuoi = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
            var hang = new List<object?>
            {
                ++stt,
                ban.SinhVien?.MaSoSinhVien,
                ban.SinhVien?.NguoiDung.HoTen,
                ban.SinhVien?.Lop,
                dot.TenDot
            };
            hang.AddRange(dsThanhPhan.Select(t => (object?)t.Diem));
            hang.AddRange(new object?[]
            {
                diemTuDong,
                ban.DiemTongDieuChinh,
                diemCuoi,
                ban.XepLoai,
                ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa ? "Đã công bố" : "Chưa công bố"
            });
            cacHang.Add(hang);
        }

        if (cacBan.Count == 0)
        {
            cacHang[0].AddRange(new object?[]
            {
                "Điểm tự động", "Điểm điều chỉnh", "Điểm cuối cùng", "Xếp loại", "Trạng thái khóa"
            });
        }

        var noiDung = MiniXlsxWriter.Ghi(cacHang, "DiemTongKet");
        var tenFileAnToan = string.Concat(maDot.Where(c => char.IsLetterOrDigit(c) || c == '-'));
        var tenFile = $"diem-tong-ket-{tenFileAnToan}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx";

        return new XuatDiemResult(
            noiDung,
            tenFile,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
    }

    // -------------------------------------------------------------------
    // Giáo vụ / Admin khóa – mở khóa
    // -------------------------------------------------------------------
    public async Task<DiemTongKetResponse> KhoaAsync(
        string maDiem, KhoaDiemRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenKhoaDiem();

        var ban = await _db.DiemTongKets
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        if (ban.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết đã được khóa trước đó.");

        if (string.IsNullOrWhiteSpace(ban.XepLoai) || ban.XepLoai == XepLoai.I)
            throw AppException.Conflict("Chưa đủ điểm để khóa/công bố.");

        var truoc = new { ban.TrangThaiKhoa, ban.NguoiKhoa, ban.NgayKhoa };

        ban.TrangThaiKhoa = TrangThaiKhoaDiem.DaKhoa;
        ban.NguoiKhoa = _currentUser.MaNguoiDung;
        ban.NgayKhoa = DateTime.UtcNow;
        ban.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.KhoaDiem, TenBang.DiemTongKet, ban.Id,
            moTa: ($"Khóa/công bố điểm tổng kết ({ban.XepLoai}). {request.GhiChu}").Trim(),
            giaTriCu: truoc,
            giaTriMoi: new { ban.TrangThaiKhoa, ban.NguoiKhoa, ban.NgayKhoa, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroKhoaDiem },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        var maNguoiDungSv = await _db.SinhViens.AsNoTracking()
            .Where(x => x.Id == ban.MaSinhVien)
            .Select(x => x.MaNguoiDung)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(maNguoiDungSv))
        {
            var diem = XepLoaiDiem.TinhDiemCuoiCung(ban.DiemTong, ban.DiemTongDieuChinh);
            await _notifier.GuiAsync(
                maNguoiDungSv,
                LoaiSuKienThongBao.CongBoDiem,
                "Điểm tổng kết đã được công bố",
                $"Điểm tổng kết thực tập của bạn là {diem:0.##} (xếp loại {ban.XepLoai}).",
                $"/diem-tong-ket/{ban.Id}",
                guiMail: true,
                cancellationToken);
        }

        return await ChiTietAsync(ban.Id, cancellationToken);
    }

    public async Task<DiemTongKetResponse> MoKhoaAsync(
        string maDiem, KhoaDiemRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenKhoaDiem();

        var ban = await _db.DiemTongKets
            .FirstOrDefaultAsync(x => x.Id == maDiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        if (ban.TrangThaiKhoa != TrangThaiKhoaDiem.DaKhoa)
            throw AppException.Conflict("Điểm tổng kết chưa được khóa.");

        var truoc = new { ban.TrangThaiKhoa, ban.NguoiKhoa, ban.NgayKhoa };

        ban.TrangThaiKhoa = TrangThaiKhoaDiem.ChuaKhoa;
        ban.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.MoHan, TenBang.DiemTongKet, ban.Id,
            moTa: ($"Mở khóa điểm tổng kết. {request.GhiChu}").Trim(),
            giaTriCu: truoc,
            giaTriMoi: new { ban.TrangThaiKhoa, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroKhoaDiem },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(ban.Id, cancellationToken);
    }

    // -------------------------------------------------------------------
    // Dashboard & xuất CSV
    // -------------------------------------------------------------------
    public async Task<DashboardDiemResponse> DashboardAsync(string maDot, CancellationToken cancellationToken = default)
    {
        if (!VaiTro.DuocXemToanBo(_currentUser.CacVaiTro))
            throw AppException.Forbidden("Bạn không có quyền xem dashboard điểm của đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var phiens = await _db.PhienOjts.AsNoTracking()
            .Include(p => p.DoanhNghiep)
            .Where(p => p.MaDot == maDot)
            .ToListAsync(cancellationToken);

        var diems = await _db.DiemTongKets.AsNoTracking()
            .Where(x => x.MaDot == maDot)
            .ToListAsync(cancellationToken);

        var rutNgung = phiens.Count(p => p.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung);

        var diemDaChot = diems.Where(x => !string.IsNullOrWhiteSpace(x.XepLoai)).ToList();

        // Đợt 3A: điểm tự động đọc theo trọng số động thay vì snapshot 2 đầu điểm cũ.
        var diemTuDongTheoBan = new Dictionary<string, decimal?>(StringComparer.Ordinal);
        foreach (var ban in diems)
        {
            var (diemTuDong, _) = await TinhLaiDiemHelper.TinhTuDongAsync(_db, ban, cancellationToken);
            diemTuDongTheoBan[ban.Id] = diemTuDong;
        }

        var diemHopLe = diemDaChot
            .Select(x => new
            {
                Ban = x,
                DiemCuoi = XepLoaiDiem.TinhDiemCuoiCung(
                    diemTuDongTheoBan.GetValueOrDefault(x.Id),
                    x.DiemTongDieuChinh)
            })
            .Where(x => x.DiemCuoi.HasValue && x.Ban.XepLoai != XepLoai.W)
            .ToList();

        var soDat = diemDaChot.Count(x => x.XepLoai is XepLoai.A or XepLoai.B or XepLoai.C or XepLoai.D);

        var dsXepLoai = XepLoai.TatCa
            .Select(loai => new DashboardXepLoaiItem
            {
                XepLoai = loai,
                SoLuong = diemDaChot.Count(x => x.XepLoai == loai)
            })
            .ToList();

        var dsDoanhNghiep = phiens
            .GroupBy(p => p.MaDoanhNghiep)
            .Select(g =>
            {
                var trongNhom = g.Select(p => Khoa(p.MaSinhVien, p.MaDot)).ToHashSet();

                var daChot = diemDaChot
                    .Where(x => trongNhom.Contains(Khoa(x.MaSinhVien, x.MaDot)))
                    .ToList();

                var diemTrungBinh = daChot
                    .Select(x => XepLoaiDiem.TinhDiemCuoiCung(
                        diemTuDongTheoBan.GetValueOrDefault(x.Id),
                        x.DiemTongDieuChinh))
                    .Where(x => x.HasValue)
                    .Select(x => x!.Value)
                    .ToList();

                return new DashboardDoanhNghiepItem
                {
                    MaDoanhNghiep = g.Key,
                    TenDoanhNghiep = g.First().DoanhNghiep?.TenDoanhNghiep,
                    SoSinhVien = g.Count(p => p.TrangThai is not (TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung)),
                    SoDaChot = daChot.Count,
                    DiemTrungBinh = diemTrungBinh.Count == 0
                        ? null
                        : Math.Round(diemTrungBinh.Average(), 2, MidpointRounding.AwayFromZero)
                };
            })
            .OrderByDescending(x => x.SoSinhVien)
            .ToList();

        var tongSinhVien = phiens.Count - rutNgung;

        return new DashboardDiemResponse
        {
            MaDot = maDot,
            TenDot = dot.TenDot,
            TongSinhVien = tongSinhVien,
            DaChot = diemDaChot.Count,
            ChuaChot = Math.Max(0, tongSinhVien - diemDaChot.Count),
            DaKhoa = diems.Count(x => x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa),
            ChuaKhoa = diems.Count(x => x.TrangThaiKhoa != TrangThaiKhoaDiem.DaKhoa),
            DiemTrungBinh = diemHopLe.Count == 0
                ? null
                : Math.Round(diemHopLe.Average(x => x.DiemCuoi!.Value), 2, MidpointRounding.AwayFromZero),
            SoDat = soDat,
            TyLeDat = diemDaChot.Count == 0
                ? null
                : Math.Round(soDat * 100m / diemDaChot.Count, 2, MidpointRounding.AwayFromZero),
            DanhSachXepLoai = dsXepLoai,
            DanhSachDoanhNghiep = dsDoanhNghiep
        };
    }

    public async Task<XuatDiemResult> XuatCsvAsync(string maDot, CancellationToken cancellationToken = default)
    {
        if (!VaiTro.DuocXemToanBo(_currentUser.CacVaiTro))
            throw AppException.Forbidden("Bạn không có quyền xuất bảng điểm của đợt.");

        var dot = await _db.DotOjts.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var items = await _db.DiemTongKets.AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Where(x => x.MaDot == maDot)
            .ToListAsync(cancellationToken);

        items = items.OrderBy(x => x.SinhVien?.MaSoSinhVien).ToList();

        var thongTin = await LayThongTinPhienAsync(items, cancellationToken);

        // Cột điểm từng thành phần động (cùng nguồn helper như Excel); đợt chưa cấu hình thì 2 cột lõi theo snapshot.
        var cacThanhPhanCuaDot = await _db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == maDot)
            .OrderBy(t => t.ThuTu)
            .ThenBy(t => t.TenThanhPhan)
            .ToListAsync(cancellationToken);
        var cacCotThanhPhan = cacThanhPhanCuaDot.Count > 0
            ? cacThanhPhanCuaDot.Select(t => $"\"{t.TenThanhPhan} ({t.TrongSo}%)\"").ToList()
            : new List<string>
            {
                $"Doanh nghiệp chấm ({dot.TrongSoDiemDoanhNghiep}%)",
                $"Giảng viên hướng dẫn ({dot.TrongSoGiangVien}%)"
            };

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', new[]
        {
            "STT", "Ma sinh vien", "Ho ten", "Lop", "Nganh hoc",
            "Giang vien huong dan", "Doanh nghiep",
            "Diem thuc tap", "Diem san pham", "Trong so DN (%)", "Trong so GV (%)"
        }.Concat(cacCotThanhPhan).Concat(new[]
        {
            "Diem tong tu dong", "Diem dieu chinh", "Diem cuoi cung",
            "Xep loai", "Trang thai khoa"
        })));

        var stt = 0;
        foreach (var ban in items)
        {
            var ct = thongTin.TryGetValue(Khoa(ban.MaSinhVien, ban.MaDot), out var tt)
                ? tt
                : null;

            // Điểm tự động + điểm từng thành phần từ cùng helper như Excel (trọng số động).
            var (diemTuDong, dsThanhPhan) = await TinhLaiDiemHelper.TinhTuDongAsync(_db, ban, cancellationToken);
            var diemCuoi = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);

            var cacCot = new List<string>
            {
                (++stt).ToString(CultureInfo.InvariantCulture),
                Csv(ban.SinhVien?.MaSoSinhVien),
                Csv(ban.SinhVien?.NguoiDung?.HoTen),
                Csv(ban.SinhVien?.Lop),
                Csv(ban.SinhVien?.NganhHoc),
                Csv(ct?.TenGiangVien),
                Csv(ct?.TenDoanhNghiep),
                So(ban.DiemThucTap),
                So(ban.DiemSanPham),
                ban.TrongSoDoanhNghiep.ToString(CultureInfo.InvariantCulture),
                ban.TrongSoGiangVien.ToString(CultureInfo.InvariantCulture)
            };
            for (var i = 0; i < cacCotThanhPhan.Count; i++)
                cacCot.Add(i < dsThanhPhan.Count ? So(dsThanhPhan[i].Diem) : string.Empty);
            cacCot.AddRange(new[]
            {
                So(diemTuDong),
                So(ban.DiemTongDieuChinh),
                So(diemCuoi),
                Csv(ban.XepLoai),
                Csv(ban.TrangThaiKhoa)
            });

            sb.AppendLine(string.Join(',', cacCot));
        }

        var noiDung = Encoding.UTF8.GetBytes(sb.ToString());
        var coBom = Encoding.UTF8.GetPreamble();
        var bytes = new byte[coBom.Length + noiDung.Length];
        coBom.CopyTo(bytes, 0);
        noiDung.CopyTo(bytes, coBom.Length);

        var maDotAnToan = string.Concat(maDot.Where(c => char.IsLetterOrDigit(c) || c == '-'));
        var tenFile = $"diem-tong-ket-{maDotAnToan}-{DateTime.Now:yyyyMMdd-HHmm}.csv";

        return new XuatDiemResult(bytes, tenFile, "text/csv; charset=utf-8");
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------
    private static string Khoa(string maSinhVien, string maDot) => maSinhVien + "|" + maDot;

    private async Task<IQueryable<DiemTongKet>> ApDungDataScopeAsync(
        IQueryable<DiemTongKet> q, CancellationToken cancellationToken)
    {
        if (VaiTro.DuocXemToanBo(_currentUser.CacVaiTro)) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maSv is null
                ? q.Where(_ => false)
                : q.Where(x => x.MaSinhVien == maSv && x.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
            return maGv is null
                ? q.Where(_ => false)
                : q.Where(x => _db.PhienOjts.Any(p =>
                    p.LaPhienChinh && p.MaDot == x.MaDot && p.MaSinhVien == x.MaSinhVien && p.MaGiangVien == maGv));
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var maDn = await DanhGiaHelper.LayMaDoanhNghiepCuaToiAsync(_db, _currentUser, cancellationToken);
            return maDn is null
                ? q.Where(_ => false)
                : q.Where(x => _db.PhienOjts.Any(p =>
                    p.LaPhienChinh && p.MaDot == x.MaDot && p.MaSinhVien == x.MaSinhVien && p.MaDoanhNghiep == maDn));
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(DiemTongKet ban, CancellationToken cancellationToken)
    {
        if (VaiTro.DuocXemToanBo(_currentUser.CacVaiTro)) return;

        var phien = await LayPhienAsync(ban.MaDot, ban.MaSinhVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy điểm tổng kết.");

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (ban.TrangThaiKhoa != TrangThaiKhoaDiem.DaKhoa
                || await DanhGiaHelper.LayMaSinhVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaSinhVien)
            {
                throw AppException.NotFound("Không tìm thấy điểm tổng kết.");
            }

            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            if (await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy điểm tổng kết.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            if (await DanhGiaHelper.LayMaDoanhNghiepCuaToiAsync(_db, _currentUser, cancellationToken) != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy điểm tổng kết.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy điểm tổng kết.");
    }

    /// <summary>Chỉ giảng viên phụ trách phiên hoặc Admin được chốt/ghi đè điểm.</summary>
    private async Task KiemTraQuyenChotAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (_currentUser.IsInRole(VaiTro.Admin)) return;

        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Chỉ giảng viên hướng dẫn hoặc Admin được chốt điểm.");

        var maGv = await DanhGiaHelper.LayMaGiangVienCuaToiAsync(_db, _currentUser, cancellationToken);
        if (maGv is null || maGv != phien.MaGiangVien)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    // Khóa/mở khóa (công bố) điểm: Trưởng khoa (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    // Kiểm cục bộ bằng IsInRole — không đụng helper VaiTro.LaQuanLyDaoTao dùng chung,
    // và không đụng luồng chốt/ghi-đè điểm của GVHD (KiemTraQuyenChotAsync giữ nguyên).
    private string? VaiTroKhoaDiem => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.LanhDaoKhoa or VaiTro.Admin);

    private void YeuCauQuyenKhoaDiem()
    {
        if (VaiTroKhoaDiem is null)
            throw AppException.Forbidden("Chỉ Trưởng khoa hoặc Admin được khóa/mở khóa điểm.");
    }

    // Đợt 2A: resolve phiên theo SV+đợt luôn ưu tiên phiên CHÍNH (phiên phụ không vào điểm tổng).
    private Task<PhienOjt?> LayPhienAsync(string maDot, string maSinhVien, CancellationToken cancellationToken)
        => _db.PhienOjts.AsNoTracking()
            .Include(p => p.DoanhNghiep)
            .Include(p => p.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Where(p => p.MaDot == maDot && p.MaSinhVien == maSinhVien)
            .OrderByDescending(p => p.LaPhienChinh)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<Dictionary<string, PhienThongTin>> LayThongTinPhienAsync(
        IReadOnlyCollection<DiemTongKet> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0) return new Dictionary<string, PhienThongTin>();

        var maDots = items.Select(x => x.MaDot).Distinct().ToList();
        var maSvs = items.Select(x => x.MaSinhVien).Distinct().ToList();

        var phiens = await _db.PhienOjts.AsNoTracking()
            .Include(p => p.DoanhNghiep)
            .Include(p => p.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Where(p => maDots.Contains(p.MaDot) && maSvs.Contains(p.MaSinhVien))
            .OrderByDescending(p => p.LaPhienChinh)
            .ToListAsync(cancellationToken);

        return phiens
            .GroupBy(p => Khoa(p.MaSinhVien, p.MaDot))
            .ToDictionary(
                g => g.Key,
                g => new PhienThongTin(
                    g.First().Id,
                    g.First().MaGiangVien,
                    g.First().GiangVien?.NguoiDung?.HoTen,
                    g.First().DoanhNghiep?.TenDoanhNghiep));
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r')
            ? '"' + value.Replace("\"", "\"\"") + '"'
            : value;
    }

    private static string So(decimal? value)
        => value.HasValue ? value.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;

    /// <summary>Tính lại điểm theo trọng số động và gán lên bản ghi tracked (chưa lưu) — lõi dùng chung Đợt 3A.</summary>
    public async Task TinhLaiDiemTongKetAsync(
        DiemTongKet ban, DotOjt dot, CancellationToken cancellationToken = default)
        => await TinhLaiDiemHelper.TinhLaiVaGanAsync(_db, ban, cancellationToken);

    /// <summary>Map kèm điểm tự động ĐÃ tính lại theo trọng số động + danh sách thành phần (gồm điểm lõi từ phiếu).</summary>
    private async Task<DiemTongKetResponse> MapDayDuAsync(
        DiemTongKet ban,
        IReadOnlyDictionary<string, PhienThongTin> thongTin,
        CancellationToken cancellationToken)
    {
        var (diemTuDong, ds) = await TinhLaiDiemHelper.TinhTuDongAsync(_db, ban, cancellationToken);
        var kq = Map(ban, thongTin);
        kq.DiemTongTuDong = diemTuDong;
        kq.DiemCuoiCung = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
        kq.DiemThanhPhan = ds.Select(t => new DiemThanhPhanItemResponse
        {
            MaThanhPhan = t.MaThanhPhan,
            TenThanhPhan = t.TenThanhPhan,
            LoaiNguoiCham = t.LoaiNguoiCham,
            TrongSo = t.TrongSo,
            Diem = t.Diem
        }).ToList();
        return kq;
    }

    private static DiemTongKetResponse Map(
        DiemTongKet ban, IReadOnlyDictionary<string, PhienThongTin> thongTin)
    {
        thongTin.TryGetValue(Khoa(ban.MaSinhVien, ban.MaDot), out var tt);

        var diemTuDong = XepLoaiDiem.TinhDiemTuDong(
            ban.DiemThucTap, ban.DiemSanPham, ban.TrongSoDoanhNghiep, ban.TrongSoGiangVien);

        return new DiemTongKetResponse
        {
            MaDiem = ban.Id,
            MaDot = ban.MaDot,
            TenDot = ban.DotOjt?.TenDot,
            MaSinhVien = ban.MaSinhVien,
            MaSoSinhVien = ban.SinhVien?.MaSoSinhVien,
            HoTenSinhVien = ban.SinhVien?.NguoiDung?.HoTen,
            Lop = ban.SinhVien?.Lop,
            NganhHoc = ban.SinhVien?.NganhHoc,
            MaPhien = tt?.MaPhien,
            MaGiangVien = tt?.MaGiangVien,
            TenGiangVien = tt?.TenGiangVien,
            TenDoanhNghiep = tt?.TenDoanhNghiep,
            DiemThucTap = ban.DiemThucTap,
            DiemSanPham = ban.DiemSanPham,
            TrongSoDoanhNghiep = ban.TrongSoDoanhNghiep,
            TrongSoGiangVien = ban.TrongSoGiangVien,
            DiemTongTuDong = diemTuDong,
            DiemTongDieuChinh = ban.DiemTongDieuChinh,
            DiemCuoiCung = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh),
            XepLoai = ban.XepLoai,
            TrangThaiKhoa = ban.TrangThaiKhoa,
            NguoiKhoa = ban.NguoiKhoa,
            TenNguoiKhoa = ban.NguoiKhoaNavigation?.HoTen,
            NgayKhoa = ban.NgayKhoa,
            LyDoSuaDiem = ban.LyDoSuaDiem,
            NgayTao = ban.NgayTao,
            NgaySua = ban.NgaySua
        };
    }
}
