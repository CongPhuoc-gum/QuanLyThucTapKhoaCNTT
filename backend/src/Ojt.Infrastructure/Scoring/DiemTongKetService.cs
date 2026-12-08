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

        return new PagedResult<DiemTongKetResponse>
        {
            Items = items.Select(x => Map(x, thongTin)).ToList(),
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
        return Map(ban, thongTin);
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
        return Map(ban, thongTin);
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

        var diemTuDong = XepLoaiDiem.TinhDiemTuDong(diemThucTap, diemSanPham, trongSoDn, trongSoGv);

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

        var diemCuoiCung = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
        ban.XepLoai = XepLoaiDiem.Tinh(diemCuoiCung, rutHoacNgung);
        ban.DaXoa = false;
        ban.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.DiemTongKets.Add(ban);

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

        var truoc = new { ban.DiemTongDieuChinh, ban.XepLoai, ban.LyDoSuaDiem };

        ban.DiemTongDieuChinh = request.DiemTongDieuChinh;
        ban.LyDoSuaDiem = string.IsNullOrWhiteSpace(request.LyDoSuaDiem) ? null : request.LyDoSuaDiem.Trim();

        var diemTuDong = XepLoaiDiem.TinhDiemTuDong(
            ban.DiemThucTap, ban.DiemSanPham, ban.TrongSoDoanhNghiep, ban.TrongSoGiangVien);

        var diemCuoiCung = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
        var rutHoacNgung = phien.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung;
        ban.XepLoai = XepLoaiDiem.Tinh(diemCuoiCung, rutHoacNgung);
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
    // Giáo vụ / Admin khóa – mở khóa
    // -------------------------------------------------------------------
    public async Task<DiemTongKetResponse> KhoaAsync(
        string maDiem, KhoaDiemRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuanLyDaoTao();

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
            giaTriMoi: new { ban.TrangThaiKhoa, ban.NguoiKhoa, ban.NgayKhoa },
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
        YeuCauQuanLyDaoTao();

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
            giaTriMoi: new { ban.TrangThaiKhoa },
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

        var diemHopLe = diemDaChot
            .Select(x => new
            {
                Ban = x,
                DiemCuoi = XepLoaiDiem.TinhDiemCuoiCung(
                    XepLoaiDiem.TinhDiemTuDong(x.DiemThucTap, x.DiemSanPham, x.TrongSoDoanhNghiep, x.TrongSoGiangVien),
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
                        XepLoaiDiem.TinhDiemTuDong(x.DiemThucTap, x.DiemSanPham, x.TrongSoDoanhNghiep, x.TrongSoGiangVien),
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

        _ = await _db.DotOjts.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var items = await _db.DiemTongKets.AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Where(x => x.MaDot == maDot)
            .ToListAsync(cancellationToken);

        items = items.OrderBy(x => x.SinhVien?.MaSoSinhVien).ToList();

        var thongTin = await LayThongTinPhienAsync(items, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', new[]
        {
            "STT", "Ma sinh vien", "Ho ten", "Lop", "Nganh hoc",
            "Giang vien huong dan", "Doanh nghiep",
            "Diem thuc tap", "Diem san pham", "Trong so DN (%)", "Trong so GV (%)",
            "Diem tong tu dong", "Diem dieu chinh", "Diem cuoi cung",
            "Xep loai", "Trang thai khoa"
        }));

        var stt = 0;
        foreach (var ban in items)
        {
            var ct = thongTin.TryGetValue(Khoa(ban.MaSinhVien, ban.MaDot), out var tt)
                ? tt
                : null;

            var diemTuDong = XepLoaiDiem.TinhDiemTuDong(
                ban.DiemThucTap, ban.DiemSanPham, ban.TrongSoDoanhNghiep, ban.TrongSoGiangVien);
            var diemCuoi = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);

            sb.AppendLine(string.Join(',', new[]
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
                ban.TrongSoGiangVien.ToString(CultureInfo.InvariantCulture),
                So(diemTuDong),
                So(ban.DiemTongDieuChinh),
                So(diemCuoi),
                Csv(ban.XepLoai),
                Csv(ban.TrangThaiKhoa)
            }));
        }

        var noiDung = Encoding.UTF8.GetBytes(sb.ToString());
        var coBom = Encoding.UTF8.GetPreamble();
        var bytes = new byte[coBom.Length + noiDung.Length];
        coBom.CopyTo(bytes, 0);
        noiDung.CopyTo(bytes, coBom.Length);

        var tenFile = $"diem-tong-ket-{maDot}-{DateTime.Now:yyyyMMdd-HHmm}.csv";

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
                    p.MaDot == x.MaDot && p.MaSinhVien == x.MaSinhVien && p.MaGiangVien == maGv));
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var maDn = await DanhGiaHelper.LayMaDoanhNghiepCuaToiAsync(_db, _currentUser, cancellationToken);
            return maDn is null
                ? q.Where(_ => false)
                : q.Where(x => _db.PhienOjts.Any(p =>
                    p.MaDot == x.MaDot && p.MaSinhVien == x.MaSinhVien && p.MaDoanhNghiep == maDn));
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

    private void YeuCauQuanLyDaoTao()
    {
        if (!VaiTro.LaQuanLyDaoTao(_currentUser.VaiTro))
            throw AppException.Forbidden("Chỉ Admin hoặc Giáo vụ được khóa/mở khóa điểm.");
    }

    private Task<PhienOjt?> LayPhienAsync(string maDot, string maSinhVien, CancellationToken cancellationToken)
        => _db.PhienOjts.AsNoTracking()
            .Include(p => p.DoanhNghiep)
            .Include(p => p.GiangVien).ThenInclude(g => g!.NguoiDung)
            .FirstOrDefaultAsync(p => p.MaDot == maDot && p.MaSinhVien == maSinhVien, cancellationToken);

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
