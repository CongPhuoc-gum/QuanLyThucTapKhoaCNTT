using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Notifications;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Nhật ký tuần: SV nộp theo tuần, mentor doanh nghiệp duyệt trước, GVHD chỉ đánh giá tổng hợp
/// và duyệt thay khi mentor quá hạn (P3.2 – P3.3).
/// </summary>
public class NhatKyTuanService : INhatKyTuanService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;

    public NhatKyTuanService(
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

    private async Task ThongBaoChoSinhVienAsync(
        string maSinhVien,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen,
        CancellationToken cancellationToken)
    {
        var maNguoiDung = await _db.SinhViens.AsNoTracking()
            .Where(x => x.Id == maSinhVien)
            .Select(x => x.MaNguoiDung)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(maNguoiDung)) return;

        await _notifier.GuiAsync(
            maNguoiDung, loaiSuKien, tieuDe, noiDung, urlDiDen, guiMail: true, cancellationToken);
    }

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<NhatKyTuanResponse>> DanhSachAsync(NhatKyTuanQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.NhatKyTuans.AsNoTracking(), cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.MaPhien))
            q = q.Where(n => n.MaPhien == query.MaPhien);

        if (query.Tuan.HasValue)
            q = q.Where(n => n.Tuan == query.Tuan.Value);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiDuyet))
            q = q.Where(n => n.TrangThaiDuyet == query.TrangThaiDuyet);

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(n => n.Tuan)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NhatKyTuanResponse
            {
                MaNhatKy = n.Id,
                MaPhien = n.MaPhien,
                Tuan = n.Tuan,
                NgayNop = n.NgayNop,
                NoiDungCongViec = n.NoiDungCongViec,
                ThanhTichDuoc = n.ThanhTichDuoc,
                VanDeKhoKhan = n.VanDeKhoKhan,
                KeHoachTuanSau = n.KeHoachTuanSau,
                UrlFileKy = n.UrlFileKy,
                CoFileDinhKem = n.DuLieuFileDinhKem != null && n.DuLieuFileDinhKem.Length > 0,
                TenFileDinhKem = n.TenFileDinhKem,
                TrangThaiDuyet = n.TrangThaiDuyet,
                NguoiDuyet = n.NguoiDuyet,
                NgayDuyet = n.NgayDuyet,
                DanhGiaMentor = n.DanhGiaMentor,
                NhanXetMentor = n.NhanXetMentor,
                DanhGiaGiangVien = n.DanhGiaGiangVien,
                NhanXetGiangVien = n.NhanXetGiangVien,
                LaDuyetThay = n.LaDuyetThay,
                LyDoDuyetThay = n.LyDoDuyetThay,
                MaSinhVien = n.PhienOjt != null ? n.PhienOjt.MaSinhVien : null,
                MaSoSinhVien = n.PhienOjt != null && n.PhienOjt.SinhVien != null
                    ? n.PhienOjt.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = n.PhienOjt != null && n.PhienOjt.SinhVien != null
                    ? n.PhienOjt.SinhVien.NguoiDung.HoTen : null,
                NgayTao = n.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<NhatKyTuanResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<NhatKyTuanResponse> ChiTietAsync(string maNhatKy, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans.AsNoTracking()
            .Include(n => n.PhienOjt).ThenInclude(p => p!.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraQuyenXemAsync(nhatKy, cancellationToken);

        return Map(nhatKy);
    }

    // -------------------------------------------------------------------
    // SV nộp / sửa / xoá
    // -------------------------------------------------------------------
    public async Task<NhatKyTuanResponse> TaoAsync(TaoNhatKyTuanRequest request, CancellationToken cancellationToken = default)
    {
        var phien = await LayPhienAsync(request.MaPhien, cancellationToken);
        await KiemTraLaSinhVienCuaPhienAsync(phien, cancellationToken);

        if (phien.TrangThai != TrangThaiPhienOjt.DangThucTap)
            throw AppException.Conflict("Phiên thực tập không ở trạng thái đang thực tập.");

        // UNIQUE (ma_phien, tuan) là ràng buộc toàn phần
        var daCo = await _db.NhatKyTuans.IgnoreQueryFilters()
            .AnyAsync(n => n.MaPhien == phien.Id && n.Tuan == request.Tuan, cancellationToken);

        if (daCo)
            throw AppException.Conflict($"Tuần {request.Tuan} đã có nhật ký.");

        var nhatKy = new NhatKyTuan
        {
            MaPhien = phien.Id,
            Tuan = request.Tuan,
            NgayNop = DateTime.UtcNow,
            NoiDungCongViec = request.NoiDungCongViec.Trim(),
            ThanhTichDuoc = request.ThanhTichDuoc?.Trim(),
            VanDeKhoKhan = request.VanDeKhoKhan?.Trim(),
            KeHoachTuanSau = request.KeHoachTuanSau?.Trim(),
            UrlFileKy = request.UrlFileKy?.Trim(),
            TrangThaiDuyet = TrangThaiDuyetNhatKy.ChoDuyet
        };

        _db.NhatKyTuans.Add(nhatKy);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: $"Nộp nhật ký tuần {nhatKy.Tuan}",
            giaTriMoi: new { nhatKy.MaPhien, nhatKy.Tuan, nhatKy.TrangThaiDuyet },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    public async Task<NhatKyTuanResponse> SuaAsync(string maNhatKy, SuaNhatKyTuanRequest request, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaSinhVienCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet is not (TrangThaiDuyetNhatKy.ChoDuyet or TrangThaiDuyetNhatKy.KhongDuyet))
            throw AppException.Conflict("Nhật ký đã được duyệt, không thể sửa.");

        var truoc = nhatKy.TrangThaiDuyet;

        nhatKy.NoiDungCongViec = request.NoiDungCongViec.Trim();
        nhatKy.ThanhTichDuoc = request.ThanhTichDuoc?.Trim();
        nhatKy.VanDeKhoKhan = request.VanDeKhoKhan?.Trim();
        nhatKy.KeHoachTuanSau = request.KeHoachTuanSau?.Trim();
        nhatKy.UrlFileKy = request.UrlFileKy?.Trim();

        // Nộp lại → quay về chờ duyệt, xoá kết quả duyệt cũ
        nhatKy.TrangThaiDuyet = TrangThaiDuyetNhatKy.ChoDuyet;
        nhatKy.NgayNop = DateTime.UtcNow;
        nhatKy.NguoiDuyet = null;
        nhatKy.NgayDuyet = null;
        nhatKy.DanhGiaMentor = null;
        nhatKy.NhanXetMentor = null;
        nhatKy.DanhGiaGiangVien = null;
        nhatKy.NhanXetGiangVien = null;
        nhatKy.LaDuyetThay = false;
        nhatKy.LyDoDuyetThay = null;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: $"Cập nhật nhật ký tuần {nhatKy.Tuan}",
            giaTriCu: new { TrangThaiDuyet = truoc },
            giaTriMoi: new { nhatKy.TrangThaiDuyet, nhatKy.NoiDungCongViec },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    public async Task XoaAsync(string maNhatKy, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaSinhVienCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet is not (TrangThaiDuyetNhatKy.ChoDuyet or TrangThaiDuyetNhatKy.KhongDuyet))
            throw AppException.Conflict("Chỉ xoá được nhật ký chưa duyệt hoặc bị trả về.");

        nhatKy.DaXoa = true;
        nhatKy.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: $"Xoá mềm nhật ký tuần {nhatKy.Tuan}",
            giaTriCu: new { nhatKy.MaPhien, nhatKy.Tuan, nhatKy.TrangThaiDuyet },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Mentor duyệt (bước 1)
    // -------------------------------------------------------------------
    public async Task<NhatKyTuanResponse> DuyetAsync(string maNhatKy, DuyetNhatKyRequest request, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaMentorCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet != TrangThaiDuyetNhatKy.ChoDuyet)
            throw AppException.Conflict("Nhật ký không ở trạng thái chờ duyệt.");

        var truoc = nhatKy.TrangThaiDuyet;

        if (request.Duyet)
        {
            if (!request.DanhGia.HasValue)
            {
                throw new AppException(
                    "Phải nhập điểm đánh giá khi duyệt nhật ký.",
                    422,
                    new Dictionary<string, string[]> { ["danhGia"] = new[] { "Điểm đánh giá không được để trống." } });
            }

            nhatKy.TrangThaiDuyet = TrangThaiDuyetNhatKy.DaDuyet;
            nhatKy.DanhGiaMentor = request.DanhGia;
            nhatKy.NhanXetMentor = request.NhanXet?.Trim();
            nhatKy.LaDuyetThay = false;
            nhatKy.LyDoDuyetThay = null;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.NhanXet))
            {
                throw new AppException(
                    "Phải ghi nhận xét khi không duyệt nhật ký.",
                    422,
                    new Dictionary<string, string[]> { ["nhanXet"] = new[] { "Nhận xét không được để trống." } });
            }

            nhatKy.TrangThaiDuyet = TrangThaiDuyetNhatKy.KhongDuyet;
            nhatKy.DanhGiaMentor = null;
            nhatKy.NhanXetMentor = request.NhanXet!.Trim();
            nhatKy.LaDuyetThay = false;
            nhatKy.LyDoDuyetThay = null;
        }

        nhatKy.NguoiDuyet = _currentUser.MaNguoiDung;
        nhatKy.NgayDuyet = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: request.Duyet ? "Mentor duyệt nhật ký tuần" : "Mentor không duyệt nhật ký tuần",
            giaTriCu: new { TrangThaiDuyet = truoc },
            giaTriMoi: new { nhatKy.TrangThaiDuyet, nhatKy.DanhGiaMentor, nhatKy.NhanXetMentor },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoChoSinhVienAsync(
            nhatKy.PhienOjt!.MaSinhVien,
            request.Duyet ? LoaiSuKienThongBao.NhatKyDuyet : LoaiSuKienThongBao.NhatKyKhongDuyet,
            request.Duyet ? "Nhật ký tuần đã được duyệt" : "Nhật ký tuần bị trả về",
            request.Duyet
                ? $"Nhật ký tuần {nhatKy.Tuan} đã được mentor duyệt."
                : $"Nhật ký tuần {nhatKy.Tuan} bị trả về. Nhận xét: {nhatKy.NhanXetMentor}",
            $"/nhat-ky-tuan/{nhatKy.Id}",
            cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    // -------------------------------------------------------------------
    // GVHD duyệt thay / đánh giá
    // -------------------------------------------------------------------
    public async Task<NhatKyTuanResponse> DuyetThayAsync(string maNhatKy, DuyetThayNhatKyRequest request, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaGiangVienCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet != TrangThaiDuyetNhatKy.ChoDuyet)
            throw AppException.Conflict("Nhật ký không ở trạng thái chờ duyệt.");

        if (!request.DanhGia.HasValue)
        {
            throw new AppException(
                "Phải nhập điểm đánh giá khi duyệt thay.",
                422,
                new Dictionary<string, string[]> { ["danhGia"] = new[] { "Điểm đánh giá không được để trống." } });
        }

        var mocNop = nhatKy.NgayNop ?? nhatKy.NgayTao;
        var hanMentor = mocNop.AddDays(GioiHanP3.SoNgayChoMentorDuyet);

        if (DateTime.UtcNow < hanMentor)
        {
            throw AppException.Conflict(
                $"Mentor còn trong thời hạn {GioiHanP3.SoNgayChoMentorDuyet} ngày " +
                $"(có thể duyệt thay từ {hanMentor:dd/MM/yyyy HH:mm}).");
        }

        var truoc = nhatKy.TrangThaiDuyet;

        nhatKy.TrangThaiDuyet = TrangThaiDuyetNhatKy.DaDuyet;
        nhatKy.LaDuyetThay = true;
        nhatKy.LyDoDuyetThay = request.LyDo.Trim();
        nhatKy.DanhGiaGiangVien = request.DanhGia;
        nhatKy.NguoiDuyet = _currentUser.MaNguoiDung;
        nhatKy.NgayDuyet = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: "Giảng viên duyệt thay mentor",
            giaTriCu: new { TrangThaiDuyet = truoc },
            giaTriMoi: new { nhatKy.TrangThaiDuyet, nhatKy.LaDuyetThay, nhatKy.LyDoDuyetThay, nhatKy.DanhGiaGiangVien },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoChoSinhVienAsync(
            nhatKy.PhienOjt!.MaSinhVien,
            LoaiSuKienThongBao.NhatKyDuyetThay,
            "Nhật ký tuần đã được duyệt thay",
            $"Nhật ký tuần {nhatKy.Tuan} đã được giảng viên duyệt thay mentor. Lý do: {nhatKy.LyDoDuyetThay}",
            $"/nhat-ky-tuan/{nhatKy.Id}",
            cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    public async Task<NhatKyTuanResponse> DanhGiaAsync(string maNhatKy, DanhGiaGiangVienRequest request, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaGiangVienCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet != TrangThaiDuyetNhatKy.DaDuyet)
            throw AppException.Conflict("Mentor phải duyệt nhật ký trước khi giảng viên đánh giá.");

        var truoc = new { nhatKy.DanhGiaGiangVien, nhatKy.NhanXetGiangVien };

        nhatKy.DanhGiaGiangVien = request.DanhGia;
        nhatKy.NhanXetGiangVien = request.NhanXet?.Trim();

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: "Giảng viên đánh giá nhật ký tuần",
            giaTriCu: truoc,
            giaTriMoi: new { nhatKy.DanhGiaGiangVien, nhatKy.NhanXetGiangVien },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------
    // -------------------------------------------------------------------
    // File đính kèm nhật ký (ảnh/PDF ≤4MB, bytea) — bằng chứng công việc của tuần
    // -------------------------------------------------------------------
    private const int KichThuocFileDinhKemToiDa = 4 * 1024 * 1024;

    private static AppException Loi422FileNhatKy(string noiDung)
        => new(noiDung, 422, new Dictionary<string, string[]> { ["file"] = new[] { noiDung } });

    private static void KiemTraFileDinhKemHopLe(string tenFile, byte[] duLieu)
    {
        var duoi = Path.GetExtension(tenFile).ToLowerInvariant();
        if (duoi is not (".pdf" or ".png" or ".jpg" or ".jpeg"))
            throw Loi422FileNhatKy("Chỉ chấp nhận file đính kèm .pdf/.png/.jpg/.jpeg.");
        if (duLieu.Length == 0)
            throw Loi422FileNhatKy("File tải lên đang trống.");
        if (duLieu.Length > KichThuocFileDinhKemToiDa)
            throw Loi422FileNhatKy("File đính kèm nhật ký tối đa 4 MB.");
        var hopLe = duoi switch
        {
            ".pdf" => duLieu.Length >= 5 && System.Text.Encoding.ASCII.GetString(duLieu, 0, 5) == "%PDF-",
            ".png" => duLieu.Length >= 8 && duLieu[0] == 0x89 && duLieu[1] == 0x50 && duLieu[2] == 0x4E && duLieu[3] == 0x47,
            _ => duLieu.Length >= 3 && duLieu[0] == 0xFF && duLieu[1] == 0xD8 && duLieu[2] == 0xFF
        };
        if (!hopLe)
            throw Loi422FileNhatKy("Nội dung file không khớp với đuôi file (kiểm tra magic bytes).");
    }

    public async Task<NhatKyTuanResponse> UploadFileAsync(string maNhatKy, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraLaSinhVienCuaPhienAsync(nhatKy.PhienOjt!, cancellationToken);

        if (nhatKy.TrangThaiDuyet != TrangThaiDuyetNhatKy.ChoDuyet)
            throw AppException.Conflict("Nhật ký đã được duyệt, không sửa được file đính kèm.");

        var tenChuan = Path.GetFileName((tenFile ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(tenChuan) || tenChuan.Length > 150)
            throw Loi422FileNhatKy("Tên file không hợp lệ.");
        KiemTraFileDinhKemHopLe(tenChuan, duLieu);

        nhatKy.TenFileDinhKem = tenChuan;
        nhatKy.ContentTypeFileDinhKem = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim()[..Math.Min(100, contentType.Trim().Length)];
        nhatKy.DuLieuFileDinhKem = duLieu;
        nhatKy.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NhatKyTuan, nhatKy.Id,
            moTa: $"Tải lên file đính kèm nhật ký tuần {nhatKy.Tuan}: {tenChuan}",
            giaTriMoi: new { nhatKy.TenFileDinhKem, KichThuoc = duLieu.LongLength },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(nhatKy.Id, cancellationToken);
    }

    public async Task<FileNhatKyResult> LayFileAsync(string maNhatKy, CancellationToken cancellationToken = default)
    {
        var nhatKy = await _db.NhatKyTuans.AsNoTracking()
            .Include(n => n.PhienOjt)
            .FirstOrDefaultAsync(n => n.Id == maNhatKy, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        await KiemTraQuyenXemAsync(nhatKy, cancellationToken);

        if (nhatKy.DuLieuFileDinhKem is not { Length: > 0 })
            throw AppException.NotFound("Nhật ký chưa có file đính kèm.");

        return new FileNhatKyResult
        {
            DuLieu = nhatKy.DuLieuFileDinhKem,
            TenFile = string.IsNullOrWhiteSpace(nhatKy.TenFileDinhKem) ? "nhat-ky-dinh-kem" : nhatKy.TenFileDinhKem!,
            ContentType = string.IsNullOrWhiteSpace(nhatKy.ContentTypeFileDinhKem) ? "application/octet-stream" : nhatKy.ContentTypeFileDinhKem!
        };
    }

    private async Task<IQueryable<NhatKyTuan>> ApDungDataScopeAsync(IQueryable<NhatKyTuan> q, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
            return maSv is null ? q.Where(_ => false) : q.Where(n => n.PhienOjt!.MaSinhVien == maSv);
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken);
            return maGv is null ? q.Where(_ => false) : q.Where(n => n.PhienOjt!.MaGiangVien == maGv);
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null)
                return q.Where(_ => false);

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                return q.Where(n => n.PhienOjt!.MaNhanVien == nhanVien.Id);

            return q.Where(n => n.PhienOjt!.MaDoanhNghiep == nhanVien.MaDoanhNghiep);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(NhatKyTuan nhatKy, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return;

        var phien = nhatKy.PhienOjt
            ?? throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (await LayMaSinhVienCuaToiAsync(cancellationToken) != phien.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy nhật ký tuần.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            if (await LayMaGiangVienCuaToiAsync(cancellationToken) != phien.MaGiangVien)
                throw AppException.NotFound("Không tìm thấy nhật ký tuần.");
            return;
        }

        if (_currentUser.IsInRole(VaiTro.NhanVienDN))
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy nhật ký tuần.");

            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo) && phien.MaNhanVien != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy nhật ký tuần.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy nhật ký tuần.");
    }

    private async Task<PhienOjt> LayPhienAsync(string maPhien, CancellationToken cancellationToken)
        => await _db.PhienOjts.AsNoTracking()
               .FirstOrDefaultAsync(p => p.Id == maPhien, cancellationToken)
           ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

    /// <summary>Chỉ chính sinh viên của phiên mới được nộp/sửa/xoá nhật ký; truy cập chéo trả 404.</summary>
    private async Task KiemTraLaSinhVienCuaPhienAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
        if (maSv is null || maSv != phien.MaSinhVien)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    /// <summary>Mentor phải thuộc đúng doanh nghiệp của phiên; nếu phiên đã gán mentor cụ thể thì phải đúng người đó.</summary>
    private async Task KiemTraLaMentorCuaPhienAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.NhanVienDN))
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var nhanVien = await _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

        if (nhanVien is null || nhanVien.MaDoanhNghiep != phien.MaDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (!VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ mentor của doanh nghiệp được duyệt nhật ký.");

        if (!string.IsNullOrWhiteSpace(phien.MaNhanVien) && phien.MaNhanVien != nhanVien.Id)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    private async Task KiemTraLaGiangVienCuaPhienAsync(PhienOjt phien, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken);
        if (maGv is null || maGv != phien.MaGiangVien)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");
    }

    private Task<string?> LayMaSinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(s => (string?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<string?> LayMaGiangVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.GiangViens.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<string?> LayMaDoanhNghiepCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(n => (string?)n.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

    private static NhatKyTuanResponse Map(NhatKyTuan n) => new()
    {
        MaNhatKy = n.Id,
        MaPhien = n.MaPhien,
        Tuan = n.Tuan,
        NgayNop = n.NgayNop,
        NoiDungCongViec = n.NoiDungCongViec,
        ThanhTichDuoc = n.ThanhTichDuoc,
        VanDeKhoKhan = n.VanDeKhoKhan,
        KeHoachTuanSau = n.KeHoachTuanSau,
        UrlFileKy = n.UrlFileKy,
        CoFileDinhKem = n.DuLieuFileDinhKem is { Length: > 0 },
        TenFileDinhKem = n.TenFileDinhKem,
        TrangThaiDuyet = n.TrangThaiDuyet,
        NguoiDuyet = n.NguoiDuyet,
        NgayDuyet = n.NgayDuyet,
        DanhGiaMentor = n.DanhGiaMentor,
        NhanXetMentor = n.NhanXetMentor,
        DanhGiaGiangVien = n.DanhGiaGiangVien,
        NhanXetGiangVien = n.NhanXetGiangVien,
        LaDuyetThay = n.LaDuyetThay,
        LyDoDuyetThay = n.LyDoDuyetThay,
        MaSinhVien = n.PhienOjt?.MaSinhVien,
        MaSoSinhVien = n.PhienOjt?.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = n.PhienOjt?.SinhVien?.NguoiDung?.HoTen,
        NgayTao = n.NgayTao
    };
}
