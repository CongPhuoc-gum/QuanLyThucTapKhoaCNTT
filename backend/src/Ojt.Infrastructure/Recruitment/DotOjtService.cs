using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>Nghiệp vụ đợt thực tập (P2.1).</summary>
public class DotOjtService : IDotOjtService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IBieuMauService? _bieuMauService;

    public DotOjtService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IBieuMauService? bieuMauService = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _bieuMauService = bieuMauService;
    }

    // Tạo/sửa/đổi trạng thái/xoá đợt: Trưởng bộ môn (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    // Giáo vụ chỉ nạp sinh viên/import đăng ký môn (không đụng các endpoint đó ở Đợt 0).
    private string? VaiTroQuanLyDot => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private void YeuCauQuyenQuanLyDot()
    {
        if (VaiTroQuanLyDot is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được tạo/sửa đợt thực tập.");
    }

    public async Task<PagedResult<DotOjtResponse>> DanhSachAsync(DotOjtQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.DotOjts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(d => d.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.NamHoc))
            q = q.Where(d => d.NamHoc == query.NamHoc);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(d => d.TenDot.ToLower().Contains(tk) || d.HocKy.ToLower().Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(d => d.NgayBatDau)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DotOjtResponse
            {
                MaDot = d.Id,
                TenDot = d.TenDot,
                HocKy = d.HocKy,
                NamHoc = d.NamHoc,
                NgayBatDau = d.NgayBatDau,
                NgayKetThuc = d.NgayKetThuc,
                HanUngTuyen = d.HanUngTuyen,
                NgayChotDanhSach = d.NgayChotDanhSach,
                NgayCongBoDiem = d.NgayCongBoDiem,
                HanNopDiem = d.HanNopDiem,
                TrangThai = d.TrangThai,
                TrongSoDiemDoanhNghiep = d.TrongSoDiemDoanhNghiep,
                TrongSoGiangVien = d.TrongSoGiangVien,
                GhiChu = d.GhiChu,
                MaHocPhan = d.MaHocPhan,
                MaQldt = d.HocPhanLienKet != null ? d.HocPhanLienKet.MaQldt : null,
                TenHocPhan = d.HocPhanLienKet != null ? d.HocPhanLienKet.TenHocPhan : null,
                LoaiMon = d.HocPhanLienKet != null ? d.HocPhanLienKet.LoaiMon : null,
                SoBaiTuyenDung = _db.BaiTuyenDungs.Count(b => b.MaDot == d.Id),
                SoDangKyHocKyDoanhNghiep = _db.DangKyMons.Count(k => k.MaDot == d.Id
                    && k.HocPhan != null && k.HocPhan.LoaiMon == LoaiHocPhan.HocKyDoanhNghiep),
                SoDangKyThucTapTotNghiep = _db.DangKyMons.Count(k => k.MaDot == d.Id
                    && k.HocPhan != null && k.HocPhan.LoaiMon == LoaiHocPhan.ThucTapTotNghiep),
                NgayTao = d.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<DotOjtResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DotOjtResponse> ChiTietAsync(string maDot, CancellationToken cancellationToken = default)
    {
        var dot = await _db.DotOjts.AsNoTracking()
            .Include(d => d.HocPhanLienKet)
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task<DotOjtResponse> TaoAsync(TaoDotOjtRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLyDot();

        var hocKy = request.HocKy.Trim();
        var namHoc = request.NamHoc.Trim();

        // Validate cấu hình thành phần điểm TRƯỚC khi tạo đợt (tổng=100/trùng tên → 422, không tạo đợt mồ côi).
        var cacThanhPhan = request.ThanhPhanDiem is { Count: > 0 }
            ? KiemTraThanhPhanDiem(request.ThanhPhanDiem)
            : ThanhPhanDiemMacDinh();

        // Học phần liên kết: BẮT BUỘC lấy từ danh mục QLDT (chỉ học phần đã có mã QLDT mới tạo đợt được) —
        // dùng để tự sinh tên đợt, học kỳ/năm học và đối chiếu ngày hiệu lực QLDT.
        if (string.IsNullOrWhiteSpace(request.MaHocPhan))
        {
            throw new AppException(
                "Phải chọn một học phần từ danh mục QLDT để tạo đợt.",
                422,
                new Dictionary<string, string[]> { ["maHocPhan"] = new[] { "Chọn học phần từ danh mục QLDT." } });
        }

        var hocPhanLienKet = await _db.HocPhans.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.MaHocPhan.Trim(), cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy học phần.");

        if (string.IsNullOrWhiteSpace(hocPhanLienKet.MaQldt))
        {
            throw new AppException(
                $"Học phần \"{hocPhanLienKet.TenHocPhan}\" chưa có mã QLDT nên không dùng để tạo đợt được. Hãy import/đồng bộ danh mục QLDT trước.",
                422,
                new Dictionary<string, string[]> { ["maHocPhan"] = new[] { "Học phần chưa có trên QLDT (thiếu mã QLDT)." } });
        }

        if (hocPhanLienKet.NgayHieuLuc.HasValue && request.NgayBatDau < hocPhanLienKet.NgayHieuLuc.Value)
        {
            var ngayHieuLuc = hocPhanLienKet.NgayHieuLuc.Value.ToString("dd/MM/yyyy");
            throw new AppException(
                $"Ngày bắt đầu đợt không được trước ngày hiệu lực QLDT ({ngayHieuLuc}) của học phần {hocPhanLienKet.TenHocPhan} do Phòng Đào tạo công bố.",
                422,
                new Dictionary<string, string[]> { ["ngayBatDau"] = new[] { $"Ngày bắt đầu đợt phải từ {ngayHieuLuc} trở đi (ngày hiệu lực QLDT của học phần liên kết)." } });
        }

        // Mặc định sinh viên có 1 tháng kể từ ngày bắt đầu đợt để ứng tuyển;
        // ngày chốt danh sách mặc định trùng hạn ứng tuyển.
        var hanUngTuyen = request.HanUngTuyen ?? request.NgayBatDau.AddMonths(1);

        // Tên đợt trống → tự sinh từ học phần liên kết.
        var tenDot = string.IsNullOrWhiteSpace(request.TenDot)
            ? SinhTenDotTuHocPhan(hocPhanLienKet, hocKy, namHoc)
            : request.TenDot.Trim();

        // UNIQUE (hoc_ky, nam_hoc, ten_dot) — kiểm tra cả bản ghi đã xoá mềm vì ràng buộc DB là unique toàn phần.
        // Nhiều học phần (HKDN/TTTN/TTCM) được mở trong cùng học kỳ/năm học nếu tên đợt khác nhau.
        var daCo = await _db.DotOjts.IgnoreQueryFilters()
            .AnyAsync(d => d.HocKy == hocKy && d.NamHoc == namHoc && d.TenDot == tenDot, cancellationToken);
        if (daCo)
            throw AppException.Conflict($"Đợt {tenDot} ({hocKy} năm học {namHoc}) đã tồn tại.");

        var ngayKetThuc = request.NgayKetThuc ?? request.NgayBatDau.AddMonths(5);

        var dot = new DotOjt
        {
            TenDot = tenDot,
            HocKy = hocKy,
            NamHoc = namHoc,
            NgayBatDau = request.NgayBatDau,
            NgayKetThuc = ngayKetThuc,
            HanUngTuyen = hanUngTuyen,
            NgayChotDanhSach = request.NgayChotDanhSach ?? hanUngTuyen,
            NgayCongBoDiem = request.NgayCongBoDiem,
            // Hạn nộp điểm cuối cùng: trống thì tự tính = ngày kết thúc + 1 tháng (= bắt đầu + 6 tháng).
            HanNopDiem = request.HanNopDiem ?? HanNopDiemMacDinh(ngayKetThuc),
            TrangThai = TrangThaiDotOjt.ChuanBi,
            TrongSoDiemDoanhNghiep = request.TrongSoDiemDoanhNghiep,
            TrongSoGiangVien = request.TrongSoGiangVien,
            NguoiTao = _currentUser.MaNguoiDung,
            GhiChu = request.GhiChu,
            MaHocPhan = hocPhanLienKet.Id
        };

        _db.DotOjts.Add(dot);

        foreach (var item in cacThanhPhan)
        {
            _db.DotThanhPhanDiems.Add(new DotThanhPhanDiem
            {
                MaDot = dot.Id,
                TenThanhPhan = item.Ten,
                LoaiNguoiCham = item.LoaiNguoiCham,
                TrongSo = item.TrongSo,
                ThuTu = item.ThuTu
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DotOjt, dot.Id,
            moTa: $"Tạo đợt thực tập {dot.TenDot}",
            giaTriMoi: new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.TrangThai, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLyDot },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        // Nhân bản bộ biểu mẫu chuẩn thành bản riêng của đợt (đợt đã lưu xong; lỗi clone không làm hỏng đợt vừa tạo).
        if (request.KemBieuMauChuan && _bieuMauService is not null)
        {
            try
            {
                await _bieuMauService.NhanBanChuanChoDotAsync(dot.Id, hocPhanLienKet?.LoaiMon, cancellationToken);
            }
            catch (Exception)
            {
                // Đợt đã tạo thành công — biểu mẫu chuẩn có thể nhân bằng nút ở màn Biểu mẫu sau.
            }
        }

        return Map(dot, 0, 0, 0);
    }

    public async Task<DotOjtResponse> SuaAsync(string maDot, SuaDotOjtRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLyDot();

        var dot = await _db.DotOjts.Include(d => d.HocPhanLienKet)
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể sửa.");

        var hocKy = request.HocKy.Trim();
        var namHoc = request.NamHoc.Trim();

        // Tên trống khi sửa thì giữ tên cũ; ngày kết thúc trống thì giữ ngày cũ.
        var tenDotMoi = string.IsNullOrWhiteSpace(request.TenDot) ? dot.TenDot : request.TenDot.Trim();
        var trungDotKhac = await _db.DotOjts.IgnoreQueryFilters()
            .AnyAsync(d => d.Id != maDot && d.HocKy == hocKy && d.NamHoc == namHoc && d.TenDot == tenDotMoi, cancellationToken);

        if (trungDotKhac)
            throw AppException.Conflict($"Đợt {tenDotMoi} ({hocKy} năm học {namHoc}) đã tồn tại.");

        var truoc = new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.NgayBatDau, dot.NgayKetThuc, dot.TrongSoDiemDoanhNghiep };

        var hanUngTuyen = request.HanUngTuyen ?? request.NgayBatDau.AddMonths(1);

        dot.TenDot = tenDotMoi;
        dot.HocKy = hocKy;
        dot.NamHoc = namHoc;
        dot.NgayBatDau = request.NgayBatDau;
        dot.NgayKetThuc = request.NgayKetThuc ?? dot.NgayKetThuc;
        dot.HanUngTuyen = hanUngTuyen;
        dot.NgayChotDanhSach = request.NgayChotDanhSach ?? hanUngTuyen;
        dot.NgayCongBoDiem = request.NgayCongBoDiem;
        // Hạn nộp điểm trống thì tự tính lại theo ngày kết thúc mới (= kết thúc + 1 tháng).
        dot.HanNopDiem = request.HanNopDiem ?? HanNopDiemMacDinh(dot.NgayKetThuc);
        dot.TrongSoDiemDoanhNghiep = request.TrongSoDiemDoanhNghiep;
        dot.TrongSoGiangVien = request.TrongSoGiangVien;
        dot.GhiChu = request.GhiChu;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DotOjt, dot.Id,
            moTa: "Cập nhật đợt thực tập",
            giaTriCu: truoc,
            giaTriMoi: new { dot.TenDot, dot.HocKy, dot.NamHoc, dot.NgayBatDau, dot.NgayKetThuc, dot.TrongSoDiemDoanhNghiep, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLyDot },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task<DotOjtResponse> DoiTrangThaiAsync(string maDot, DoiTrangThaiDotRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLyDot();

        var dot = await _db.DotOjts.Include(d => d.HocPhanLienKet)
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai == request.TrangThai)
            throw AppException.Conflict("Đợt đã ở trạng thái này.");

        if (dot.TrangThai == TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt đã khóa, không thể đổi trạng thái.");

        var truoc = dot.TrangThai;
        dot.TrangThai = request.TrangThai;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DotOjt, dot.Id,
            moTa: "Đổi trạng thái đợt thực tập",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { TrangThai = dot.TrangThai, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLyDot },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(dot,
            await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.HocKyDoanhNghiep, cancellationToken),
            await DemDangKyAsync(maDot, LoaiHocPhan.ThucTapTotNghiep, cancellationToken));
    }

    public async Task XoaAsync(string maDot, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLyDot();

        var dot = await _db.DotOjts.Include(d => d.HocPhanLienKet)
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai != TrangThaiDotOjt.ChuanBi)
            throw AppException.Conflict("Chỉ xoá được đợt đang ở trạng thái Chuẩn bị.");

        var soBai = await _db.BaiTuyenDungs.CountAsync(b => b.MaDot == maDot, cancellationToken);
        if (soBai > 0)
            throw AppException.Conflict($"Đợt đang có {soBai} bài tuyển dụng, không thể xoá.");

        dot.DaXoa = true;
        dot.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.DotOjt, dot.Id,
            moTa: "Xoá mềm đợt thực tập",
            giaTriCu: new { dot.TenDot, dot.HocKy, dot.NamHoc },
            giaTriMoi: new { VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLyDot },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private static DotOjtResponse Map(DotOjt d, int soBai, int soDangKyHkdn, int soDangKyTttn) => new()
    {
        MaDot = d.Id,
        TenDot = d.TenDot,
        HocKy = d.HocKy,
        NamHoc = d.NamHoc,
        NgayBatDau = d.NgayBatDau,
        NgayKetThuc = d.NgayKetThuc,
        HanUngTuyen = d.HanUngTuyen,
        NgayChotDanhSach = d.NgayChotDanhSach,
        NgayCongBoDiem = d.NgayCongBoDiem,
        HanNopDiem = d.HanNopDiem,
        TrangThai = d.TrangThai,
        TrongSoDiemDoanhNghiep = d.TrongSoDiemDoanhNghiep,
        TrongSoGiangVien = d.TrongSoGiangVien,
        GhiChu = d.GhiChu,
        MaHocPhan = d.MaHocPhan,
        MaQldt = d.HocPhanLienKet?.MaQldt,
        TenHocPhan = d.HocPhanLienKet?.TenHocPhan,
        LoaiMon = d.HocPhanLienKet?.LoaiMon,
        SoBaiTuyenDung = soBai,
        SoDangKyHocKyDoanhNghiep = soDangKyHkdn,
        SoDangKyThucTapTotNghiep = soDangKyTttn,
        NgayTao = d.NgayTao
    };

    private async Task<int> DemDangKyAsync(string maDot, string loaiMon, CancellationToken cancellationToken)
        => await _db.DangKyMons.AsNoTracking()
            .CountAsync(d => d.MaDot == maDot && d.HocPhan != null && d.HocPhan.LoaiMon == loaiMon, cancellationToken);

    // -------------------------------------------------------------------
    // Thành phần điểm động (Đợt 2A — chỉ lưu cấu hình, công thức điểm ở Đợt 3)
    // -------------------------------------------------------------------
    private sealed record ThanhPhanDaKiemTra(string Ten, string LoaiNguoiCham, int TrongSo, int ThuTu);

    private static List<ThanhPhanDaKiemTra> ThanhPhanDiemMacDinh() => new()
    {
        new("Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, 30, 1),
        new("Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, 70, 2)
    };

    private static AppException Loi422ThanhPhan(string noiDung)
        => new(noiDung, 422,
            new Dictionary<string, string[]> { ["thanhPhanDiem"] = new[] { noiDung } });

    private static List<ThanhPhanDaKiemTra> KiemTraThanhPhanDiem(List<ThanhPhanDiemItemRequest>? danhSach)
    {
        if (danhSach is null || danhSach.Count == 0)
            throw Loi422ThanhPhan("Danh sách thành phần điểm không được để trống.");

        var ketQua = new List<ThanhPhanDaKiemTra>(danhSach.Count);
        var tenDaCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tong = 0;

        for (var i = 0; i < danhSach.Count; i++)
        {
            var item = danhSach[i];
            var ten = item.TenThanhPhan?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(ten))
                throw Loi422ThanhPhan("Tên thành phần điểm không được để trống.");
            if (ten.Length > 150)
                throw Loi422ThanhPhan("Tên thành phần điểm tối đa 150 ký tự.");
            if (!tenDaCo.Add(ten))
                throw Loi422ThanhPhan($"Tên thành phần điểm \"{ten}\" bị trùng trong đợt.");

            var loai = item.LoaiNguoiCham?.Trim() ?? string.Empty;
            if (!LoaiNguoiChamDiem.HopLe(loai))
                throw Loi422ThanhPhan("Loại người chấm phải là DoanhNghiep, GiangVienHD, HoiDong hoặc TruongBoMon.");

            if (item.TrongSo < 1 || item.TrongSo > 100)
                throw Loi422ThanhPhan("Trọng số mỗi thành phần điểm phải trong khoảng 1–100.");

            tong += item.TrongSo;
            ketQua.Add(new ThanhPhanDaKiemTra(ten, loai, item.TrongSo, item.ThuTu ?? i + 1));
        }

        if (tong != 100)
            throw Loi422ThanhPhan($"Tổng trọng số các thành phần điểm phải bằng 100 (hiện tại {tong}).");

        return ketQua;
    }

    private static readonly TimeZoneInfo MuiGioVietNam = TimMuiGioVietNam();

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
                // Thử id tiếp theo (Windows vs IANA).
            }
        }

        return TimeZoneInfo.Utc;
    }

    /// <summary>Hạn nộp điểm mặc định: ngày kết thúc + 1 tháng, cuối ngày 23:59:59 giờ Việt Nam (đổi sang UTC để lưu timestamptz).</summary>
    private static DateTime HanNopDiemMacDinh(DateOnly ngayKetThuc)
    {
        var mocVn = ngayKetThuc.AddMonths(1).ToDateTime(new TimeOnly(23, 59, 59));
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(mocVn, DateTimeKind.Unspecified), MuiGioVietNam);
    }

    private static string SinhTenDotTuHocPhan(HocPhan? hocPhan, string hocKy, string namHoc)
    {
        if (hocPhan is null)
            return $"Đợt {hocKy} {namHoc}";

        var cacPhan = new[] { hocPhan.TenHocPhan, hocPhan.KhoaApDung, hocKy, namHoc }
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p!.Trim());
        var ten = string.Join(" ", cacPhan);
        return ten.Length > 100 ? ten[..100] : ten;
    }

    private async Task<bool> DaCoDiemTrongDotAsync(string maDot, CancellationToken cancellationToken)
    {
        var cacPhien = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == maDot)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        if (cacPhien.Count == 0) return false;

        return await _db.DanhGiaThucTaps.AnyAsync(g => cacPhien.Contains(g.MaPhien), cancellationToken)
               || await _db.DanhGiaSanPhams.AnyAsync(g => cacPhien.Contains(g.MaPhien), cancellationToken);
    }

    public async Task<List<ThanhPhanDiemResponse>> DanhSachThanhPhanDiemAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        var coDot = await _db.DotOjts.AsNoTracking()
            .AnyAsync(d => d.Id == maDot, cancellationToken);
        if (!coDot)
            throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var items = await _db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == maDot)
            .OrderBy(t => t.ThuTu)
            .ThenBy(t => t.TenThanhPhan)
            .ToListAsync(cancellationToken);

        return items.Select(t => new ThanhPhanDiemResponse
        {
            MaThanhPhanDiem = t.Id,
            TenThanhPhan = t.TenThanhPhan,
            LoaiNguoiCham = t.LoaiNguoiCham,
            TrongSo = t.TrongSo,
            ThuTu = t.ThuTu
        }).ToList();
    }

    public async Task<List<ThanhPhanDiemResponse>> LuuThanhPhanDiemAsync(
        string maDot,
        LuuThanhPhanDiemRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLyDot();

        var coDot = await _db.DotOjts.AsNoTracking()
            .AnyAsync(d => d.Id == maDot, cancellationToken);
        if (!coDot)
            throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var cacThanhPhan = KiemTraThanhPhanDiem(request.ThanhPhanDiem);

        if (await DaCoDiemTrongDotAsync(maDot, cancellationToken))
            throw AppException.Conflict("Đợt đã có điểm thành phần — không thể sửa trọng số điểm nữa.");

        // Thay toàn bộ: xoá mềm cấu hình cũ rồi thêm mới trong cùng lần lưu.
        var cu = await _db.DotThanhPhanDiems
            .Where(t => t.MaDot == maDot)
            .ToListAsync(cancellationToken);
        foreach (var t in cu)
        {
            t.DaXoa = true;
            t.NgaySua = DateTime.UtcNow;
        }

        foreach (var item in cacThanhPhan)
        {
            _db.DotThanhPhanDiems.Add(new DotThanhPhanDiem
            {
                MaDot = maDot,
                TenThanhPhan = item.Ten,
                LoaiNguoiCham = item.LoaiNguoiCham,
                TrongSo = item.TrongSo,
                ThuTu = item.ThuTu
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DotThanhPhanDiem, maDot,
            moTa: "Cập nhật thành phần điểm của đợt",
            giaTriMoi: new
            {
                MaDot = maDot,
                ThanhPhan = cacThanhPhan.Select(t => new { t.Ten, t.LoaiNguoiCham, t.TrongSo, t.ThuTu }).ToList(),
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLyDot
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await DanhSachThanhPhanDiemAsync(maDot, cancellationToken);
    }
}
