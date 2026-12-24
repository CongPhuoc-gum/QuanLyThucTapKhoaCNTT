using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Infrastructure.Notifications;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>Nghiệp vụ ứng tuyển: SV nộp hồ sơ – DN mời PV online – DN tiếp nhận/ từ chối (P2.4 – P2.6).</summary>
public class UngTuyenService : IUngTuyenService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IEmailSender _email;
    private readonly IThongBaoNotifier _notifier;
    private readonly string? _publicBaseUrl;

    public UngTuyenService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IEmailSender email,
        IThongBaoNotifier notifier,
        string? publicBaseUrl = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _email = email;
        _notifier = notifier;
        _publicBaseUrl = publicBaseUrl;
    }

    private bool LaQuanLy => _currentUser.IsInRole(VaiTro.Admin) || _currentUser.IsInRole(VaiTro.GiaoVu);

    private bool LaDoanhNghiep => _currentUser.IsInRole(VaiTro.NhanVienDN);

    private Task<string?> LayMaDoanhNghiepCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .Where(x => x.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(x => (string?)x.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<NhanVienDn?> LayNhanVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

    /// <summary>HR (hoặc CaHai) mới được đăng bài, lọc hồ sơ và gán mentor.</summary>
    private static bool LaHr(NhanVienDn? nhanVien)
        => nhanVien is not null && VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo);

    /// <summary>Mentor (hoặc CaHai) mới được chấm điểm / duyệt nhật ký.</summary>
    private static bool LaMentor(NhanVienDn? nhanVien)
        => nhanVien is not null && VaiTroNoiBo.LaMentor(nhanVien.VaiTroNoiBo);

    private Task<SinhVien?> LaySinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

    public async Task<PagedResult<HoSoUngTuyenResponse>> DanhSachAsync(HoSoUngTuyenQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.HoSoUngTuyens.AsNoTracking().AsQueryable();

        // DataScope: SV chỉ thấy hồ sơ của mình; DN chỉ thấy hồ sơ nộp vào bài của mình
        if (_currentUser.IsInRole(VaiTro.SinhVien) && !LaQuanLy)
        {
            var sv = await LaySinhVienCuaToiAsync(cancellationToken);
            if (sv is null)
                return new PagedResult<HoSoUngTuyenResponse> { Items = Array.Empty<HoSoUngTuyenResponse>(), Page = page, PageSize = pageSize };

            q = q.Where(h => h.MaSinhVien == sv.Id);
        }
        else if (LaDoanhNghiep && !LaQuanLy)
        {
            var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken);
            if (nhanVien is null)
                return new PagedResult<HoSoUngTuyenResponse> { Items = Array.Empty<HoSoUngTuyenResponse>(), Page = page, PageSize = pageSize };

            q = q.Where(h => h.BaiTuyenDung!.MaDoanhNghiep == nhanVien.MaDoanhNghiep);

            // Mentor chỉ thấy hồ sơ mình được gán; HR/CaHai thấy toàn bộ hồ sơ của doanh nghiệp.
            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                q = q.Where(h => h.MaMentor == nhanVien.Id);
        }

        if (!string.IsNullOrWhiteSpace(query.MaBai))
            q = q.Where(h => h.MaBai == query.MaBai);

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(h => h.BaiTuyenDung!.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(h => h.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(h => h.SinhVien!.NguoiDung.HoTen.ToLower().Contains(tk)
                             || h.SinhVien!.MaSoSinhVien.ToLower().Contains(tk)
                             || h.BaiTuyenDung!.TenViTri.ToLower().Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(h => h.NgayNop)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(h => new HoSoUngTuyenResponse
            {
                MaHoSo = h.Id,
                MaBai = h.MaBai,
                TenViTri = h.BaiTuyenDung != null ? h.BaiTuyenDung.TenViTri : null,
                TenDoanhNghiep = h.BaiTuyenDung != null && h.BaiTuyenDung.DoanhNghiep != null
                    ? h.BaiTuyenDung.DoanhNghiep.TenDoanhNghiep : null,
                MaDot = h.BaiTuyenDung != null ? h.BaiTuyenDung.MaDot : null,
                MaSinhVien = h.MaSinhVien,
                MaSoSinhVien = h.SinhVien != null ? h.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = h.SinhVien != null ? h.SinhVien.NguoiDung.HoTen : null,
                EmailSinhVien = h.SinhVien != null ? h.SinhVien.NguoiDung.Email : null,
                Lop = h.SinhVien != null ? h.SinhVien.Lop : null,
                NganhHoc = h.SinhVien != null ? h.SinhVien.NganhHoc : null,
                MaHoSoCaNhan = h.MaHoSoCaNhan,
                TieuDeHoSo = h.HoSoCaNhan != null ? h.HoSoCaNhan.TieuDe : null,
                ViTriMongMuon = h.HoSoCaNhan != null ? h.HoSoCaNhan.ViTriMongMuon : null,
                UrlFileCv = h.HoSoCaNhan != null ? h.HoSoCaNhan.UrlFileCv : null,
                UrlHoSoNangLucSo = h.HoSoCaNhan != null ? h.HoSoCaNhan.UrlHoSoNangLucSo : null,
                CoFileCv = h.HoSoCaNhan != null && h.HoSoCaNhan.TenFileCv != null,
                TenFileCv = h.HoSoCaNhan != null ? h.HoSoCaNhan.TenFileCv : null,
                MaMentor = h.MaMentor,
                TenMentor = h.Mentor != null && h.Mentor.NguoiDung != null ? h.Mentor.NguoiDung.HoTen : null,
                EmailMentor = h.Mentor != null && h.Mentor.NguoiDung != null ? h.Mentor.NguoiDung.Email : null,
                NgayGanMentor = h.NgayGanMentor,
                TrangThai = h.TrangThai,
                NguonTiepNhan = h.NguonTiepNhan,
                NgayNop = h.NgayNop,
                NgayPhongVan = h.NgayPhongVan,
                HinhThucPhongVan = h.HinhThucPhongVan,
                KetQuaPhongVan = h.KetQuaPhongVan,
                LyDoTuChoi = h.LyDoTuChoi,
                NgayQuyetDinh = h.NgayQuyetDinh,
                NgayTao = h.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<HoSoUngTuyenResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<HoSoUngTuyenResponse> ChiTietAsync(string maHoSo, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoUngTuyens.AsNoTracking()
            .Include(h => h.BaiTuyenDung).ThenInclude(b => b!.DoanhNghiep)
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(h => h.HoSoCaNhan)
            .Include(h => h.Mentor).ThenInclude(n => n!.NguoiDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        await KiemTraQuyenXemAsync(hoSo, cancellationToken);

        return Map(hoSo);
    }

    public async Task<HoSoUngTuyenResponse> NopHoSoAsync(NopHoSoRequest request, CancellationToken cancellationToken = default)
    {
        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        var bai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DotOjt)
            .FirstOrDefaultAsync(b => b.Id == request.MaBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (bai.TrangThaiDuyet != TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Bài tuyển dụng chưa được duyệt.");

        if (bai.TrangThaiTuyen != TrangThaiTuyen.DangTuyen)
            throw AppException.Conflict("Bài tuyển dụng đã đóng.");

        if (bai.HanNopUngTuyen.HasValue && bai.HanNopUngTuyen.Value < DateOnly.FromDateTime(DateTime.UtcNow))
            throw AppException.Conflict("Đã quá hạn nộp hồ sơ cho bài tuyển dụng này.");

        // Hạn ứng tuyển chung của đợt: sinh viên có 1 tháng kể từ ngày bắt đầu đợt.
        // Quá hạn thì giáo vụ phân công thực tập trực tiếp, không nhận hồ sơ tự nộp nữa.
        var hanUngTuyenDot = bai.DotOjt?.HanUngTuyen ?? bai.DotOjt?.NgayChotDanhSach;
        if (hanUngTuyenDot.HasValue && hanUngTuyenDot.Value < DateOnly.FromDateTime(DateTime.UtcNow))
            throw AppException.Conflict(
                $"Đã quá hạn ứng tuyển của đợt ({hanUngTuyenDot.Value:dd/MM/yyyy}). " +
                "Sinh viên chưa tìm được chỗ thực tập sẽ được giáo vụ phân công.");

        if (bai.SoLuongConLai <= 0)
            throw AppException.Conflict("Bài tuyển dụng đã hết slot.");

        // Hồ sơ (CV) phải là của chính sinh viên đang đăng nhập
        var hoSoCaNhan = await _db.HoSoCaNhans.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == request.MaHoSoCaNhan && h.MaSinhVien == sv.Id, cancellationToken);

        if (hoSoCaNhan is null)
            throw new AppException(
                "Hồ sơ ứng tuyển không hợp lệ.",
                422,
                new Dictionary<string, string[]>
                {
                    ["maHoSoCaNhan"] = new[] { "Hồ sơ không tồn tại hoặc không thuộc về bạn." }
                });

        // Ràng buộc DB là UNIQUE toàn phần nên phải kiểm tra cả bản ghi đã xoá mềm.
        // Bản ghi còn sống trùng thật vẫn 409; bản ghi ĐÃ HỦY (xoá mềm) thì khôi phục như ThemTrucTiepAsync.
        var hoSoCu = await _db.HoSoUngTuyens.IgnoreQueryFilters()
            .FirstOrDefaultAsync(h => h.MaSinhVien == sv.Id && h.MaBai == bai.Id, cancellationToken);

        if (hoSoCu is not null && !hoSoCu.DaXoa)
            throw AppException.Conflict("Bạn đã ứng tuyển bài tuyển dụng này.");

        var now = DateTime.UtcNow;
        var hoSo = hoSoCu ?? new HoSoUngTuyen
        {
            MaSinhVien = sv.Id,
            MaBai = bai.Id
        };

        hoSo.MaHoSoCaNhan = hoSoCaNhan.Id;
        hoSo.TrangThai = TrangThaiHoSoUngTuyen.ChoDuyet;
        hoSo.NgayNop = now;
        hoSo.NguonTiepNhan = NguonTiepNhan.Thuong;
        hoSo.DaXoa = false;
        hoSo.NgaySua = now;
        hoSo.LyDoTuChoi = null;
        hoSo.KetQuaPhongVan = null;
        hoSo.NgayPhongVan = null;
        hoSo.HinhThucPhongVan = null;
        hoSo.NguoiQuyetDinh = null;
        hoSo.NgayQuyetDinh = null;
        hoSo.MaMentor = null;
        hoSo.NgayGanMentor = null;

        if (hoSoCu is null) _db.HoSoUngTuyens.Add(hoSo);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: hoSoCu is null
                ? $"Sinh viên nộp hồ sơ “{hoSoCaNhan.TieuDe}” vào bài {bai.TenViTri}"
                : $"Sinh viên nộp lại hồ sơ “{hoSoCaNhan.TieuDe}” vào bài {bai.TenViTri} (khôi phục bản ghi đã hủy)",
            giaTriMoi: new { hoSo.MaSinhVien, hoSo.MaBai, hoSo.MaHoSoCaNhan, hoSo.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(hoSo.Id, cancellationToken);
    }

    /// <summary>
    /// Giảng viên / giáo vụ / admin thêm hồ sơ sinh viên vào bài tuyển dụng.
    /// Bỏ qua hạn nộp và số lượng còn lại; hồ sơ vào thẳng trạng thái Tiếp nhận.
    /// </summary>
    public async Task<HoSoUngTuyenResponse> ThemSinhVienAsync(ThemSinhVienVaoBaiRequest request, CancellationToken cancellationToken = default)
    {
        if (!LaQuanLy && !_currentUser.IsInRole(VaiTro.GiangVien))
            throw AppException.Forbidden("Chỉ giảng viên, giáo vụ hoặc admin được thêm sinh viên vào bài tuyển dụng.");

        var bai = await _db.BaiTuyenDungs
            .FirstOrDefaultAsync(b => b.Id == request.MaBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (bai.TrangThaiDuyet != TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Bài tuyển dụng chưa được duyệt.");

        var sv = await _db.SinhViens.AsNoTracking()
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.Id == request.MaSinhVien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy sinh viên.");

        string? maHoSoCaNhan = request.MaHoSoCaNhan;
        if (string.IsNullOrWhiteSpace(maHoSoCaNhan))
        {
            maHoSoCaNhan = await _db.HoSoCaNhans.AsNoTracking()
                .Where(h => h.MaSinhVien == sv.Id)
                .OrderByDescending(h => h.NgayTao)
                .Select(h => (string?)h.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            var hopLe = await _db.HoSoCaNhans.AsNoTracking()
                .AnyAsync(h => h.Id == maHoSoCaNhan && h.MaSinhVien == sv.Id, cancellationToken);

            if (!hopLe)
                throw new AppException(
                    "Hồ sơ ứng tuyển không hợp lệ.",
                    422,
                    new Dictionary<string, string[]>
                    {
                        ["maHoSoCaNhan"] = new[] { "Hồ sơ không tồn tại hoặc không thuộc về sinh viên." }
                    });
        }

        var now = DateTime.UtcNow;

        // UNIQUE (ma_sinh_vien, ma_bai) là toàn phần → phải xét cả bản ghi xoá mềm
        var tonTai = await _db.HoSoUngTuyens.IgnoreQueryFilters()
            .FirstOrDefaultAsync(h => h.MaSinhVien == sv.Id && h.MaBai == bai.Id, cancellationToken);

        if (tonTai is not null && !tonTai.DaXoa)
            throw AppException.Conflict("Sinh viên đã có hồ sơ ứng tuyển cho bài tuyển dụng này.");

        HoSoUngTuyen hoSo;
        if (tonTai is not null)
        {
            hoSo = tonTai;
            hoSo.DaXoa = false;
            hoSo.NgaySua = now;
        }
        else
        {
            hoSo = new HoSoUngTuyen { MaSinhVien = sv.Id, MaBai = bai.Id };
            _db.HoSoUngTuyens.Add(hoSo);
        }

        hoSo.MaHoSoCaNhan = maHoSoCaNhan;
        hoSo.NguonTiepNhan = NguonTiepNhan.ThemTrucTiep;
        hoSo.TrangThai = TrangThaiHoSoUngTuyen.TiepNhan;
        hoSo.NgayNop = hoSo.NgayNop ?? now;
        hoSo.NguoiQuyetDinh = _currentUser.MaNguoiDung;
        hoSo.NgayQuyetDinh = now;
        hoSo.KetQuaPhongVan = "Được thêm trực tiếp bởi giảng viên/giáo vụ";
        hoSo.LyDoTuChoi = null;

        // Còn slot thì trừ cho khớp số liệu; đã đủ chỉ tiêu vẫn cho thêm (theo yêu cầu nghiệp vụ)
        if (bai.SoLuongConLai > 0)
        {
            bai.SoLuongConLai -= 1;
            bai.PhienBan += 1;
            if (bai.SoLuongConLai == 0)
                bai.TrangThaiTuyen = TrangThaiTuyen.DaDong;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: $"Thêm sinh viên {sv.MaSoSinhVien} vào bài {bai.TenViTri}",
            giaTriMoi: new { hoSo.MaSinhVien, hoSo.MaBai, hoSo.MaHoSoCaNhan, hoSo.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await _notifier.GuiAsync(
            sv.MaNguoiDung,
            LoaiSuKienThongBao.HeThong,
            "Được thêm vào bài tuyển dụng",
            $"Bạn đã được thêm vào vị trí {bai.TenViTri}. Vui lòng kiểm tra hồ sơ ứng tuyển.",
            $"/ho-so-ung-tuyen/{hoSo.Id}",
            guiMail: true,
            cancellationToken);

        // Trả về bản ghi vừa tạo — không qua kiểm tra quyền xem vì người thêm không phụ trách phiên của SV.
        var ketQua = await _db.HoSoUngTuyens.AsNoTracking()
            .Include(h => h.BaiTuyenDung).ThenInclude(b => b!.DoanhNghiep)
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(h => h.HoSoCaNhan)
            .FirstAsync(h => h.Id == hoSo.Id, cancellationToken);

        return Map(ketQua);
    }

    public async Task<HoSoUngTuyenResponse> MoiPhongVanAsync(string maHoSo, MoiPhongVanRequest request, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoUngTuyens
            .Include(h => h.BaiTuyenDung)
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        await KiemTraQuyenQuanLyHoSoAsync(hoSo, cancellationToken);

        KiemTraKhongPhaiHoSoRandom(hoSo);

        if (hoSo.TrangThai is TrangThaiHoSoUngTuyen.TiepNhan or TrangThaiHoSoUngTuyen.TuChoi)
            throw AppException.Conflict("Hồ sơ đã có kết quả cuối cùng, không thể mời phỏng vấn.");

        // P2.6 (MVP): chỉ hỗ trợ phỏng vấn online
        if (request.HinhThuc != HinhThucPhongVan.Online)
            throw new AppException(
                "MVP chỉ hỗ trợ phỏng vấn online.",
                422,
                new Dictionary<string, string[]>
                {
                    ["hinhThuc"] = new[] { "Hình thức phỏng vấn phải là ONLINE." }
                });

        var now = DateTime.UtcNow;
        var truoc = hoSo.TrangThai;

        hoSo.TrangThai = TrangThaiHoSoUngTuyen.MoiPV;
        hoSo.NgayPhongVan = request.NgayPhongVan;
        hoSo.HinhThucPhongVan = HinhThucPhongVan.Online;
        hoSo.KetQuaPhongVan = request.GhiChu;
        hoSo.NguoiQuyetDinh = _currentUser.MaNguoiDung;
        hoSo.NgayQuyetDinh = now;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: "Mời sinh viên phỏng vấn online",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { hoSo.TrangThai, hoSo.NgayPhongVan, hoSo.HinhThucPhongVan },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        var mauMoiPv = MauMailCatalog.TatCa.First(m => m.MaMau == "MoiPhongVan");
        var dienBienMoiPv = new Dictionary<string, string?>
        {
            ["{TenViTri}"] = hoSo.BaiTuyenDung?.TenViTri ?? "thực tập",
            ["{TenDoanhNghiep}"] = hoSo.BaiTuyenDung?.DoanhNghiep?.TenDoanhNghiep ?? "doanh nghiệp",
            ["{ThoiGian}"] = request.NgayPhongVan.ToString("dd/MM/yyyy HH:mm")
        };
        var daGui = await _email.GuiHtmlAsync(
            hoSo.SinhVien!.NguoiDung.Email,
            MauMailCatalog.DienBien(mauMoiPv.TieuDeMau, dienBienMoiPv),
            MauMailCatalog.DienBien(mauMoiPv.NoiDungMau, dienBienMoiPv),
            MailHtmlBuilder.Dung(
                MauMailCatalog.DienBien(mauMoiPv.TieuDeMau, dienBienMoiPv),
                MauMailCatalog.DienBien(mauMoiPv.NoiDungMau, dienBienMoiPv),
                $"/ung-tuyen?maBai={hoSo.MaBai}", _publicBaseUrl, hoSo.SinhVien.NguoiDung.HoTen),
            cancellationToken);

        // Thông báo trong ứng dụng (email đã gửi ở trên nên không gửi trùng)
        await _notifier.GuiAsync(
            hoSo.SinhVien.MaNguoiDung,
            LoaiSuKienThongBao.MoiPhongVan,
            "Mời phỏng vấn thực tập",
            $"Bạn được mời phỏng vấn online cho vị trí {hoSo.BaiTuyenDung?.TenViTri} " +
            $"vào {request.NgayPhongVan:dd/MM/yyyy HH:mm}.",
            $"/ho-so-ung-tuyen/{hoSo.Id}",
            guiMail: false,
            cancellationToken);

        var ketQua = await ChiTietAsync(hoSo.Id, cancellationToken);
        ketQua.DaGuiEmail = daGui;
        return ketQua;
    }

    public async Task<KetQuaTiepNhanResponse> KetQuaPhongVanAsync(string maHoSo, KetQuaPhongVanRequest request, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoUngTuyens
            .Include(h => h.BaiTuyenDung)
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        await KiemTraQuyenQuanLyHoSoAsync(hoSo, cancellationToken);

        // Đợt 2B: DN không được từ chối hồ sơ được phân công bắt buộc lúc chốt danh sách.
        if (!request.TiepNhan)
            KiemTraKhongPhaiHoSoRandom(hoSo);

        if (hoSo.TrangThai is TrangThaiHoSoUngTuyen.TiepNhan or TrangThaiHoSoUngTuyen.TuChoi)
            throw AppException.Conflict("Hồ sơ đã có kết quả cuối cùng.");

        if (hoSo.TrangThai != TrangThaiHoSoUngTuyen.MoiPV)
            throw AppException.Conflict("Cần mời sinh viên phỏng vấn trước khi nhập kết quả.");

        var maBai = hoSo.MaBai;
        var now = DateTime.UtcNow;
        var daGui = false;
        var soLuongConLai = 0;
        var phienBan = 0;
        var tenViTri = hoSo.BaiTuyenDung?.TenViTri ?? "thực tập";

        if (request.TiepNhan)
        {
            await KiemTraVaGanMentorAsync(hoSo, request.MaMentor, cancellationToken);

            // P2.5 — trừ slot trong transaction, khoá dòng bài tuyển dụng để tránh trừ quá số lượng
            var tx = await MoTransactionAsync(cancellationToken);
            try
            {
                var bai = await KhoaBaiTuyenDungAsync(maBai, cancellationToken);

                if (bai.SoLuongConLai <= 0)
                    throw AppException.Conflict("Bài tuyển dụng đã hết slot.");

                bai.SoLuongConLai -= 1;
                bai.PhienBan += 1;

                // Hết slot thì tự đóng bài
                if (bai.SoLuongConLai == 0)
                    bai.TrangThaiTuyen = TrangThaiTuyen.DaDong;

                hoSo.TrangThai = TrangThaiHoSoUngTuyen.TiepNhan;
                hoSo.NguoiQuyetDinh = _currentUser.MaNguoiDung;
                hoSo.NgayQuyetDinh = now;
                hoSo.KetQuaPhongVan = request.KetQuaPhongVan;
                hoSo.LyDoTuChoi = null;

                await _db.SaveChangesAsync(cancellationToken);

                if (tx is not null) await tx.CommitAsync(cancellationToken);

                soLuongConLai = bai.SoLuongConLai;
                phienBan = bai.PhienBan;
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

            var mauDat = MauMailCatalog.TatCa.First(m => m.MaMau == "KetQuaPhongVan_Dat");
            var tenMentorDat = string.IsNullOrWhiteSpace(hoSo.MaMentor)
                ? "mentor phụ trách"
                : await _db.NhanVienDns.AsNoTracking()
                    .Where(n => n.Id == hoSo.MaMentor)
                    .Select(n => n.NguoiDung != null ? n.NguoiDung.HoTen : null)
                    .FirstOrDefaultAsync(cancellationToken) ?? "mentor phụ trách";
            var tenDnDat = await _db.DoanhNghieps.AsNoTracking()
                .Where(d => d.Id == hoSo.BaiTuyenDung!.MaDoanhNghiep)
                .Select(d => d.TenDoanhNghiep).FirstOrDefaultAsync(cancellationToken) ?? "doanh nghiệp";
            var dienDat = new Dictionary<string, string?>
            {
                ["{TenNguoiNhan}"] = hoSo.SinhVien!.NguoiDung.HoTen,
                ["{TenViTri}"] = tenViTri,
                ["{TenDoanhNghiep}"] = tenDnDat,
                ["{TenMentor}"] = tenMentorDat
            };
            daGui = await _email.GuiHtmlAsync(
                hoSo.SinhVien!.NguoiDung.Email,
                MauMailCatalog.DienBien(mauDat.TieuDeMau, dienDat),
                MauMailCatalog.DienBien(mauDat.NoiDungMau, dienDat),
                MailHtmlBuilder.Dung(
                    MauMailCatalog.DienBien(mauDat.TieuDeMau, dienDat),
                    MauMailCatalog.DienBien(mauDat.NoiDungMau, dienDat),
                    "/phien-ojt", _publicBaseUrl, hoSo.SinhVien.NguoiDung.HoTen),
                cancellationToken);

            await _notifier.GuiAsync(
                hoSo.SinhVien.MaNguoiDung,
                LoaiSuKienThongBao.KetQuaPhongVan,
                "Kết quả phỏng vấn: Được tiếp nhận",
                $"Chúc mừng! Bạn đã được tiếp nhận vào vị trí {tenViTri}.",
                $"/ho-so-ung-tuyen/{hoSo.Id}",
                guiMail: false,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(hoSo.MaMentor))
            {
                var mentor = await _db.NhanVienDns.AsNoTracking()
                    .Include(n => n.NguoiDung)
                    .FirstOrDefaultAsync(n => n.Id == hoSo.MaMentor, cancellationToken);

                if (mentor is not null && !string.IsNullOrWhiteSpace(mentor.MaNguoiDung))
                {
                    await _notifier.GuiAsync(
                        mentor.MaNguoiDung,
                        LoaiSuKienThongBao.HeThong,
                        "Bạn được gán phụ trách sinh viên thực tập",
                        $"Bạn phụ trách sinh viên {hoSo.SinhVien?.NguoiDung.HoTen} cho vị trí {tenViTri}.",
                        $"/ung-tuyen?maBai={hoSo.MaBai}",
                        guiMail: true,
                        cancellationToken);
                }
            }
        }
        else
        {
            hoSo.TrangThai = TrangThaiHoSoUngTuyen.TuChoi;
            hoSo.NguoiQuyetDinh = _currentUser.MaNguoiDung;
            hoSo.NgayQuyetDinh = now;
            hoSo.LyDoTuChoi = request.LyDoTuChoi?.Trim();
            hoSo.KetQuaPhongVan = request.KetQuaPhongVan;

            await _db.SaveChangesAsync(cancellationToken);

            var bai = await _db.BaiTuyenDungs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken);
            soLuongConLai = bai?.SoLuongConLai ?? 0;
            phienBan = bai?.PhienBan ?? 0;

            var mauKhong = MauMailCatalog.TatCa.First(m => m.MaMau == "KetQuaPhongVan_Khong");
            var tenDnKhong = await _db.DoanhNghieps.AsNoTracking()
                .Where(d => d.Id == hoSo.BaiTuyenDung!.MaDoanhNghiep)
                .Select(d => d.TenDoanhNghiep).FirstOrDefaultAsync(cancellationToken) ?? "doanh nghiệp";
            var dienKhong = new Dictionary<string, string?>
            {
                ["{TenNguoiNhan}"] = hoSo.SinhVien!.NguoiDung.HoTen,
                ["{TenViTri}"] = tenViTri,
                ["{TenDoanhNghiep}"] = tenDnKhong
            };
            daGui = await _email.GuiHtmlAsync(
                hoSo.SinhVien!.NguoiDung.Email,
                MauMailCatalog.DienBien(mauKhong.TieuDeMau, dienKhong),
                MauMailCatalog.DienBien(mauKhong.NoiDungMau, dienKhong) +
                    (string.IsNullOrWhiteSpace(hoSo.LyDoTuChoi) ? "" : $"\nLý do: {hoSo.LyDoTuChoi}"),
                MailHtmlBuilder.Dung(
                    MauMailCatalog.DienBien(mauKhong.TieuDeMau, dienKhong),
                    MauMailCatalog.DienBien(mauKhong.NoiDungMau, dienKhong) +
                        (string.IsNullOrWhiteSpace(hoSo.LyDoTuChoi) ? "" : $"\nLý do: {hoSo.LyDoTuChoi}"),
                    "/bang-tin", _publicBaseUrl, hoSo.SinhVien.NguoiDung.HoTen),
                cancellationToken);

            await _notifier.GuiAsync(
                hoSo.SinhVien.MaNguoiDung,
                LoaiSuKienThongBao.KetQuaPhongVan,
                "Kết quả phỏng vấn: Chưa được tiếp nhận",
                $"Rất tiếc, bạn chưa được tiếp nhận vào vị trí {tenViTri}." +
                (string.IsNullOrWhiteSpace(hoSo.LyDoTuChoi) ? "" : $" Lý do: {hoSo.LyDoTuChoi}"),
                $"/ho-so-ung-tuyen/{hoSo.Id}",
                guiMail: false,
                cancellationToken);
        }

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: request.TiepNhan ? "Tiếp nhận sinh viên (trừ slot)" : "Từ chối sinh viên",
            giaTriCu: new { TrangThai = TrangThaiHoSoUngTuyen.MoiPV },
            giaTriMoi: new { hoSo.TrangThai, soLuongConLai, phienBan },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new KetQuaTiepNhanResponse
        {
            MaHoSo = hoSo.Id,
            TrangThai = hoSo.TrangThai,
            SoLuongConLai = soLuongConLai,
            PhienBan = phienBan,
            DaGuiEmail = daGui
        };
    }

    public async Task<HoSoUngTuyenResponse> GanMentorAsync(string maHoSo, GanMentorRequest request, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoUngTuyens
            .Include(h => h.BaiTuyenDung)
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        await KiemTraQuyenQuanLyHoSoAsync(hoSo, cancellationToken);

        if (hoSo.TrangThai == TrangThaiHoSoUngTuyen.TuChoi)
            throw AppException.Conflict("Hồ sơ đã bị từ chối, không thể gán mentor.");

        var mentor = await KiemTraVaGanMentorAsync(hoSo, request.MaMentor, cancellationToken, batBuoc: true);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: $"Gán mentor {mentor!.NguoiDung?.HoTen ?? mentor.Id} phụ trách sinh viên",
            giaTriMoi: new { hoSo.MaMentor, hoSo.NgayGanMentor },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        if (!string.IsNullOrWhiteSpace(mentor.MaNguoiDung))
        {
            await _notifier.GuiAsync(
                mentor.MaNguoiDung,
                LoaiSuKienThongBao.HeThong,
                "Bạn được gán phụ trách sinh viên thực tập",
                $"Bạn phụ trách sinh viên {hoSo.SinhVien?.NguoiDung.HoTen} cho vị trí {hoSo.BaiTuyenDung?.TenViTri}.",
                $"/ung-tuyen?maBai={hoSo.MaBai}",
                guiMail: true,
                cancellationToken);
        }

        return await ChiTietAsync(hoSo.Id, cancellationToken);
    }

    public async Task<List<NhanVienDnResponse>> DanhSachMentorAsync(string? maDoanhNghiep, CancellationToken cancellationToken = default)
    {
        string? maDn = maDoanhNghiep;

        if (!LaQuanLy)
        {
            var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken)
                ?? throw AppException.Forbidden("Tài khoản chưa được gắn với doanh nghiệp nào.");
            maDn = nhanVien.MaDoanhNghiep;
        }

        var q = _db.NhanVienDns.AsNoTracking()
            .Include(n => n.NguoiDung)
            .Where(n => n.VaiTroNoiBo == VaiTroNoiBo.Mentor || n.VaiTroNoiBo == VaiTroNoiBo.CaHai);

        if (!string.IsNullOrWhiteSpace(maDn))
            q = q.Where(n => n.MaDoanhNghiep == maDn);

        return await q
            .OrderBy(n => n.NguoiDung!.HoTen)
            .Select(n => new NhanVienDnResponse
            {
                MaNhanVien = n.Id,
                HoTen = n.NguoiDung != null ? n.NguoiDung.HoTen : null,
                Email = n.NguoiDung != null ? n.NguoiDung.Email : null,
                ChucDanh = n.ChucDanh,
                BoPhan = n.BoPhan,
                VaiTroNoiBo = n.VaiTroNoiBo,
                SoSinhVienHuongDanToiDa = n.SoSinhVienHuongDanToiDa
            })
            .ToListAsync(cancellationToken);
    }

    // -----------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -----------------------------------------------------------------------
    private async Task KiemTraQuyenXemAsync(HoSoUngTuyen hoSo, CancellationToken cancellationToken)
    {
        if (LaQuanLy) return;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var sv = await LaySinhVienCuaToiAsync(cancellationToken);
            if (sv is null || sv.Id != hoSo.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
            return;
        }

        if (LaDoanhNghiep)
        {
            var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken);
            if (nhanVien is null || hoSo.BaiTuyenDung?.MaDoanhNghiep != nhanVien.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

            // Mentor chỉ xem hồ sơ mình được gán; HR/CaHai xem toàn bộ hồ sơ của doanh nghiệp.
            if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo) && hoSo.MaMentor != nhanVien.Id)
                throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
    }

    /// <summary>Đợt 2B: hồ sơ RandomChotDanhSach là phân công bắt buộc — không hủy/không từ chối (kể cả DN).</summary>
    private static void KiemTraKhongPhaiHoSoRandom(HoSoUngTuyen hoSo)
    {
        if (hoSo.NguonTiepNhan == NguonTiepNhan.RandomChotDanhSach)
        {
            throw AppException.Conflict(
                "Hồ sơ được phân công bắt buộc theo chốt danh sách. Liên hệ Trưởng bộ môn để đổi chỗ.");
        }
    }

    public async Task HuyAsync(string maHoSo, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoUngTuyens
            .Include(h => h.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(h => h.Id == maHoSo, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        // SV chỉ hủy được hồ sơ của mình; truy cập chéo → 404 như DataScope hiện có.
        if (hoSo.SinhVien?.MaNguoiDung != _currentUser.MaNguoiDung)
            throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        KiemTraKhongPhaiHoSoRandom(hoSo);

        if (hoSo.TrangThai is TrangThaiHoSoUngTuyen.TiepNhan or TrangThaiHoSoUngTuyen.TuChoi)
            throw AppException.Conflict("Hồ sơ đã có kết quả cuối cùng, không thể hủy.");

        hoSo.DaXoa = true;
        hoSo.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.HoSoUngTuyen, hoSo.Id,
            moTa: "Sinh viên hủy hồ sơ ứng tuyển",
            giaTriCu: new { hoSo.TrangThai, hoSo.MaBai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private async Task KiemTraQuyenQuanLyHoSoAsync(HoSoUngTuyen hoSo, CancellationToken cancellationToken)
    {
        if (LaQuanLy) return;

        var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken);
        if (nhanVien is null || hoSo.BaiTuyenDung?.MaDoanhNghiep != nhanVien.MaDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ HR của doanh nghiệp được lọc hồ sơ, mời phỏng vấn và gán mentor.");
    }

    /// <summary>
    /// Kiểm tra mentor hợp lệ và gán cho hồ sơ. Khi tiếp nhận: nếu doanh nghiệp có mentor thì
    /// bắt buộc phải gán (theo yêu cầu luồng HR lọc hồ sơ rồi chuyển mentor).
    /// </summary>
    private async Task<NhanVienDn?> KiemTraVaGanMentorAsync(
        HoSoUngTuyen hoSo,
        string? maMentor,
        CancellationToken cancellationToken,
        bool batBuoc = false)
    {
        var maDn = hoSo.BaiTuyenDung?.MaDoanhNghiep
            ?? await _db.BaiTuyenDungs.AsNoTracking()
                .Where(b => b.Id == hoSo.MaBai)
                .Select(b => b.MaDoanhNghiep)
                .FirstOrDefaultAsync(cancellationToken);

        var mentorId = !string.IsNullOrWhiteSpace(maMentor) ? maMentor.Trim() : hoSo.MaMentor;

        if (string.IsNullOrWhiteSpace(mentorId))
        {
            // HR đồng thời là mentor (CaHai) → tự nhận hồ sơ thay vì bắt chọn lại.
            var nhanVienCuaToi = await LayNhanVienCuaToiAsync(cancellationToken);
            if (nhanVienCuaToi is not null
                && nhanVienCuaToi.MaDoanhNghiep == maDn
                && VaiTroNoiBo.LaMentor(nhanVienCuaToi.VaiTroNoiBo))
            {
                mentorId = nhanVienCuaToi.Id;
            }
        }

        if (string.IsNullOrWhiteSpace(mentorId))
        {
            var coMentor = await _db.NhanVienDns.AsNoTracking().AnyAsync(
                n => n.MaDoanhNghiep == maDn
                     && (n.VaiTroNoiBo == VaiTroNoiBo.Mentor || n.VaiTroNoiBo == VaiTroNoiBo.CaHai),
                cancellationToken);

            if (batBuoc || coMentor)
                throw new AppException(
                    "Cần gán mentor trước khi tiếp nhận sinh viên.",
                    422,
                    new Dictionary<string, string[]>
                    {
                        ["maMentor"] = new[] { "Chọn mentor phụ trách cho sinh viên." }
                    });

            // Doanh nghiệp chưa có mentor nào → cho phép để trống, bổ sung khi tạo phiên thực tập.
            return null;
        }

        var mentor = await _db.NhanVienDns
            .Include(n => n.NguoiDung)
            .FirstOrDefaultAsync(n => n.Id == mentorId, cancellationToken);

        if (mentor is null || mentor.MaDoanhNghiep != maDn)
            throw new AppException(
                "Mentor không hợp lệ.",
                422,
                new Dictionary<string, string[]>
                {
                    ["maMentor"] = new[] { "Mentor không tồn tại hoặc không thuộc doanh nghiệp." }
                });

        if (!VaiTroNoiBo.LaMentor(mentor.VaiTroNoiBo))
            throw new AppException(
                "Nhân viên được chọn không phải mentor.",
                422,
                new Dictionary<string, string[]>
                {
                    ["maMentor"] = new[] { "Chỉ nhân viên có loại Mentor hoặc CaHai mới được gán." }
                });

        if (hoSo.MaMentor != mentor.Id)
        {
            hoSo.MaMentor = mentor.Id;
            hoSo.NgayGanMentor = DateTime.UtcNow;
        }

        return mentor;
    }

    /// <summary>Provider InMemory (unit test) không hỗ trợ transaction nên chỉ mở khi là relational.</summary>
    private async Task<IDbContextTransaction?> MoTransactionAsync(CancellationToken cancellationToken)
        => _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

    /// <summary>Khoá dòng bài tuyển dụng (SELECT ... FOR UPDATE) để trừ slot an toàn khi có request đồng thời.</summary>
    private async Task<BaiTuyenDung> KhoaBaiTuyenDungAsync(string maBai, CancellationToken cancellationToken)
    {
        if (_db.Database.IsRelational())
        {
            return await _db.BaiTuyenDungs
                .FromSqlInterpolated($"SELECT * FROM bai_tuyen_dung WHERE ma_bai = {maBai} AND da_xoa = FALSE FOR UPDATE")
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");
        }

        return await _db.BaiTuyenDungs
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");
    }

    private static HoSoUngTuyenResponse Map(HoSoUngTuyen h) => new()
    {
        MaHoSo = h.Id,
        MaBai = h.MaBai,
        TenViTri = h.BaiTuyenDung?.TenViTri,
        TenDoanhNghiep = h.BaiTuyenDung?.DoanhNghiep?.TenDoanhNghiep,
        MaDot = h.BaiTuyenDung?.MaDot,
        MaSinhVien = h.MaSinhVien,
        MaSoSinhVien = h.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = h.SinhVien?.NguoiDung?.HoTen,
        EmailSinhVien = h.SinhVien?.NguoiDung?.Email,
        Lop = h.SinhVien?.Lop,
        NganhHoc = h.SinhVien?.NganhHoc,
        MaHoSoCaNhan = h.MaHoSoCaNhan,
        TieuDeHoSo = h.HoSoCaNhan?.TieuDe,
        ViTriMongMuon = h.HoSoCaNhan?.ViTriMongMuon,
        UrlFileCv = h.HoSoCaNhan?.UrlFileCv,
        UrlHoSoNangLucSo = h.HoSoCaNhan?.UrlHoSoNangLucSo,
        CoFileCv = h.HoSoCaNhan?.TenFileCv != null,
        TenFileCv = h.HoSoCaNhan?.TenFileCv,
        MaMentor = h.MaMentor,
        TenMentor = h.Mentor?.NguoiDung?.HoTen,
        EmailMentor = h.Mentor?.NguoiDung?.Email,
        NgayGanMentor = h.NgayGanMentor,
        TrangThai = h.TrangThai,
        NguonTiepNhan = h.NguonTiepNhan,
        NgayNop = h.NgayNop,
        NgayPhongVan = h.NgayPhongVan,
        HinhThucPhongVan = h.HinhThucPhongVan,
        KetQuaPhongVan = h.KetQuaPhongVan,
        LyDoTuChoi = h.LyDoTuChoi,
        NgayQuyetDinh = h.NgayQuyetDinh,
        NgayTao = h.NgayTao
    };
}

