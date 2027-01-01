using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.DeXuatDoanhNghiep;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Application.Notifications;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Notifications;

namespace Ojt.Infrastructure.Companies;

/// <summary>
/// Đề xuất doanh nghiệp (Đợt 1): GV/giáo vụ/Admin đề xuất → Trưởng bộ môn/Trưởng khoa/Admin duyệt
/// (mail cảm ơn tới DN) → Giáo vụ/Admin tạo doanh_nghiep (DangHopTac, chống trùng MST) → cấp tài khoản HR/Mentor.
/// </summary>
public class DeXuatDoanhNghiepService : IDeXuatDoanhNghiepService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;
    private readonly IEmailSender _email;
    private readonly IConfiguration _configuration;

    public DeXuatDoanhNghiepService(
        IAppDbContext db,
        ICurrentUser currentUser,
        IAuditLogger audit,
        IThongBaoNotifier notifier,
        IEmailSender email,
        IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _notifier = notifier;
        _email = email;
        _configuration = configuration;
    }

    private string MatKhauMacDinh => _configuration["Auth:DefaultPassword"] ?? "Abc123456@";

    private string? _publicBaseUrl => _configuration["Smtp:PublicBaseUrl"];

    // Duyệt/từ chối đề xuất: Trưởng bộ môn/Trưởng khoa (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    private string? VaiTroDuyet => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin);

    // Tạo DN/cấp tài khoản: Trưởng bộ môn/Admin (kể cả kiêm nhiệm qua CacVaiTro) —
    // khớp nút bấm trên giao diện (R_VAN_HANH) và phân quyền đã thu hẹp Giáo vụ.
    private string? VaiTroQuanLy => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private bool LaXemTatCa => _currentUser.CacVaiTro.Any(v =>
        v is VaiTro.GiaoVu or VaiTro.Admin or VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa);

    private bool LaNguoiDeXuat => _currentUser.IsInRole(VaiTro.GiangVien)
                                  || _currentUser.IsInRole(VaiTro.GiaoVu)
                                  || _currentUser.IsInRole(VaiTro.Admin);

    private static string? ChuanHoa(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();

    private static string? ChuanHoaEmail(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim().ToLowerInvariant();

    private void YeuCauQuyenDuyet()
    {
        if (VaiTroDuyet is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn, Trưởng khoa hoặc Admin được duyệt/từ chối đề xuất doanh nghiệp.");
    }

    private void YeuCauQuyenQuanLy()
    {
        if (VaiTroQuanLy is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được tạo doanh nghiệp/cấp tài khoản.");
    }

    private void YeuCauQuyenXem()
    {
        if (!LaXemTatCa && !LaNguoiDeXuat)
            throw AppException.Forbidden("Bạn không có quyền xem đề xuất doanh nghiệp.");
    }

    public async Task<DeXuatDoanhNghiepResponse> TaoAsync(
        TaoDeXuatDoanhNghiepRequest request,
        CancellationToken cancellationToken = default)
    {
        var deXuat = new DeXuatDoanhNghiep
        {
            MaNguoiDeXuat = _currentUser.MaNguoiDung ?? string.Empty,
            TenDoanhNghiep = request.TenDoanhNghiep.Trim(),
            MaSoThue = NhanVienDnAccountHelper.ChuanHoaMaSoThue(request.MaSoThue),
            DiaChi = ChuanHoa(request.DiaChi),
            EmailLienHe = ChuanHoaEmail(request.EmailLienHe),
            DienThoaiLienHe = ChuanHoa(request.DienThoaiLienHe),
            NguoiLienHe = ChuanHoa(request.NguoiLienHe),
            Website = ChuanHoa(request.Website),
            HoTenHr = ChuanHoa(request.HoTenHr) ?? string.Empty,
            EmailHr = ChuanHoaEmail(request.EmailHr) ?? string.Empty,
            DienThoaiHr = ChuanHoa(request.DienThoaiHr),
            HoTenMentor = ChuanHoa(request.HoTenMentor),
            EmailMentor = ChuanHoaEmail(request.EmailMentor),
            DienThoaiMentor = ChuanHoa(request.DienThoaiMentor),
            SoSvDuKien = request.SoSvDuKien,
            GhiChu = ChuanHoa(request.GhiChu),
            TrangThai = TrangThaiDeXuatDoanhNghiep.ChoDuyet
        };

        _db.DeXuatDoanhNghieps.Add(deXuat);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DeXuatDoanhNghiep, deXuat.Id,
            moTa: $"Đề xuất doanh nghiệp {deXuat.TenDoanhNghiep}",
            giaTriMoi: new
            {
                deXuat.TenDoanhNghiep,
                deXuat.MaSoThue,
                deXuat.EmailHr,
                deXuat.TrangThai,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(deXuat.Id, cancellationToken);
    }

    public async Task<PagedResult<DeXuatDoanhNghiepResponse>> DanhSachAsync(
        DeXuatDoanhNghiepQuery query,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenXem();

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.DeXuatDoanhNghieps.AsNoTracking().AsQueryable();

        // Người đề xuất chỉ thấy đề xuất của mình; nhóm xem-tất-cả thấy toàn bộ.
        if (!LaXemTatCa)
            q = q.Where(d => d.MaNguoiDeXuat == _currentUser.MaNguoiDung);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(d => d.TrangThai == query.TrangThai);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(d => d.TenDoanhNghiep.ToLower().Contains(tk)
                             || d.MaSoThue.ToLower().Contains(tk)
                             || d.EmailHr.ToLower().Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var entities = await q
            .Include(d => d.NguoiDeXuat)
            .OrderByDescending(d => d.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var items = entities.Select(Map).ToList();

        return new PagedResult<DeXuatDoanhNghiepResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DeXuatDoanhNghiepResponse> ChiTietAsync(
        string maDeXuat,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenXem();

        var deXuat = await _db.DeXuatDoanhNghieps.AsNoTracking()
            .Include(d => d.NguoiDeXuat)
            .Include(d => d.NguoiDuyet)
            .Include(d => d.DoanhNghiep)
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        // Truy cập chéo đề xuất của người khác (ngoài nhóm xem tất cả) → 404 như DataScope hiện có.
        if (!LaXemTatCa && deXuat.MaNguoiDeXuat != _currentUser.MaNguoiDung)
            throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        return Map(deXuat);
    }

    public async Task<DeXuatDoanhNghiepResponse> DuyetAsync(
        string maDeXuat,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyet();

        var deXuat = await _db.DeXuatDoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        if (deXuat.TrangThai != TrangThaiDeXuatDoanhNghiep.ChoDuyet)
            throw AppException.Conflict("Đề xuất doanh nghiệp đã được xử lý.");

        deXuat.TrangThai = TrangThaiDeXuatDoanhNghiep.DaDuyet;
        deXuat.MaNguoiDuyet = _currentUser.MaNguoiDung;
        deXuat.NgayDuyet = DateTime.UtcNow;
        deXuat.LyDoTuChoi = null;
        deXuat.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DeXuatDoanhNghiep, deXuat.Id,
            moTa: "Duyệt đề xuất doanh nghiệp",
            giaTriCu: new { TrangThai = TrangThaiDeXuatDoanhNghiep.ChoDuyet },
            giaTriMoi: new
            {
                deXuat.TrangThai,
                deXuat.MaNguoiDuyet,
                deXuat.NgayDuyet,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroDuyet
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        // Mail cảm ơn tới email liên hệ của DN (lỗi mail không hỏng nghiệp vụ).
        if (!string.IsNullOrWhiteSpace(deXuat.EmailLienHe))
        {
            try
            {
                var mauCamOn = MauMailCatalog.TatCa.First(m => m.MaMau == "ThuCamOnDn");
                var dienCamOn = new Dictionary<string, string?> { ["{TenDoanhNghiep}"] = deXuat.TenDoanhNghiep };
                var tieuDeCamOn = MauMailCatalog.DienBien(mauCamOn.TieuDeMau, dienCamOn);
                var noiDungCamOn = MauMailCatalog.DienBien(mauCamOn.NoiDungMau, dienCamOn);
                await _email.GuiHtmlAsync(
                    deXuat.EmailLienHe,
                    tieuDeCamOn,
                    noiDungCamOn,
                    MailHtmlBuilder.Dung(tieuDeCamOn, noiDungCamOn, null, _publicBaseUrl, deXuat.TenDoanhNghiep),
                    cancellationToken);
            }
            catch
            {
                // Lỗi mail không được làm hỏng nghiệp vụ chính (đã lưu trạng thái duyệt ở trên).
            }
        }

        // Thông báo trong hệ thống cho người đề xuất.
        await _notifier.GuiAsync(
            deXuat.MaNguoiDeXuat,
            LoaiSuKienThongBao.HeThong,
            "Đề xuất doanh nghiệp đã được duyệt",
            $"Đề xuất doanh nghiệp {deXuat.TenDoanhNghiep} đã được duyệt. Trưởng bộ môn có thể tạo hồ sơ doanh nghiệp và cấp tài khoản HR/Mentor.",
            $"/de-xuat-doanh-nghiep/{deXuat.Id}",
            guiMail: false,
            cancellationToken);

        return await ChiTietAsync(deXuat.Id, cancellationToken);
    }

    public async Task<DeXuatDoanhNghiepResponse> TuChoiAsync(
        string maDeXuat,
        TuChoiDeXuatDoanhNghiepRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyet();

        var deXuat = await _db.DeXuatDoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        if (deXuat.TrangThai != TrangThaiDeXuatDoanhNghiep.ChoDuyet)
            throw AppException.Conflict("Đề xuất doanh nghiệp đã được xử lý.");

        if (string.IsNullOrWhiteSpace(request.LyDo))
        {
            throw new AppException(
                "Phải ghi lý do khi từ chối đề xuất.",
                422,
                new Dictionary<string, string[]> { ["lyDo"] = new[] { "Lý do không được để trống." } });
        }

        deXuat.TrangThai = TrangThaiDeXuatDoanhNghiep.DaTuChoi;
        deXuat.MaNguoiDuyet = _currentUser.MaNguoiDung;
        deXuat.NgayDuyet = DateTime.UtcNow;
        deXuat.LyDoTuChoi = request.LyDo.Trim();
        deXuat.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DeXuatDoanhNghiep, deXuat.Id,
            moTa: "Từ chối đề xuất doanh nghiệp",
            giaTriCu: new { TrangThai = TrangThaiDeXuatDoanhNghiep.ChoDuyet },
            giaTriMoi: new
            {
                deXuat.TrangThai,
                deXuat.LyDoTuChoi,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroDuyet
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await _notifier.GuiAsync(
            deXuat.MaNguoiDeXuat,
            LoaiSuKienThongBao.HeThong,
            "Đề xuất doanh nghiệp bị từ chối",
            $"Đề xuất doanh nghiệp {deXuat.TenDoanhNghiep} đã bị từ chối. Lý do: {deXuat.LyDoTuChoi}",
            $"/de-xuat-doanh-nghiep/{deXuat.Id}",
            guiMail: false,
            cancellationToken);

        return await ChiTietAsync(deXuat.Id, cancellationToken);
    }

    public async Task<TaoDoanhNghiepTuDeXuatResponse> TaoDoanhNghiepAsync(
        string maDeXuat,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var deXuat = await _db.DeXuatDoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        if (deXuat.TrangThai != TrangThaiDeXuatDoanhNghiep.DaDuyet)
            throw AppException.Conflict("Chỉ tạo được doanh nghiệp từ đề xuất đã duyệt.");

        if (!string.IsNullOrWhiteSpace(deXuat.MaDoanhNghiep))
            throw AppException.Conflict("Đề xuất này đã tạo doanh nghiệp.");

        var mst = NhanVienDnAccountHelper.ChuanHoaMaSoThue(deXuat.MaSoThue);

        // Chống trùng MST đã chuẩn hoá: tìm DN chưa xoá có MST chuẩn hoá trùng.
        var cacMst = await _db.DoanhNghieps.AsNoTracking()
            .Select(d => new { d.Id, d.TenDoanhNghiep, d.MaSoThue })
            .ToListAsync(cancellationToken);
        var daCo = cacMst.FirstOrDefault(d =>
            NhanVienDnAccountHelper.ChuanHoaMaSoThue(d.MaSoThue) == mst);

        if (daCo is not null)
        {
            deXuat.MaDoanhNghiep = daCo.Id;
            deXuat.NgaySua = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            await _audit.GhiAsync(
                HanhDong.Sua, TenBang.DeXuatDoanhNghiep, deXuat.Id,
                moTa: "Gắn đề xuất với doanh nghiệp đã có trong hệ thống (trùng MST)",
                giaTriMoi: new
                {
                    deXuat.MaDoanhNghiep,
                    Reused = true,
                    VaiTroChinh = _currentUser.VaiTro,
                    VaiTroThaoTac = VaiTroQuanLy
                },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            return new TaoDoanhNghiepTuDeXuatResponse
            {
                MaDeXuat = deXuat.Id,
                MaDoanhNghiep = daCo.Id,
                TenDoanhNghiep = daCo.TenDoanhNghiep,
                Reused = true
            };
        }

        var doanhNghiep = new DoanhNghiep
        {
            TenDoanhNghiep = deXuat.TenDoanhNghiep,
            MaSoThue = mst,
            Website = deXuat.Website,
            EmailLienHe = deXuat.EmailLienHe,
            SoDienThoaiLienHe = deXuat.DienThoaiLienHe,
            DiaChiTruSo = deXuat.DiaChi,
            DiaChiChiNhanhThucTap = deXuat.DiaChi,
            LoaiDoanhNghiep = LoaiDoanhNghiep.LienKet,
            // Đã duyệt = hợp tác ngay, không có trạng thái chờ hợp tác.
            TrangThai = TrangThaiDoanhNghiep.DangHopTac,
            NgayBatDauHopTac = DateOnly.FromDateTime(DateTime.UtcNow),
            NguonGoc = "DeXuat",
            GhiChu = $"Tạo từ đề xuất doanh nghiệp {deXuat.Id}."
        };

        _db.DoanhNghieps.Add(doanhNghiep);
        await _db.SaveChangesAsync(cancellationToken);

        deXuat.MaDoanhNghiep = doanhNghiep.Id;
        deXuat.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DoanhNghiep, doanhNghiep.Id,
            moTa: "Tạo doanh nghiệp từ đề xuất đã duyệt",
            giaTriMoi: new
            {
                doanhNghiep.TenDoanhNghiep,
                doanhNghiep.MaSoThue,
                doanhNghiep.TrangThai,
                doanhNghiep.NguonGoc,
                MaDeXuat = deXuat.Id,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new TaoDoanhNghiepTuDeXuatResponse
        {
            MaDeXuat = deXuat.Id,
            MaDoanhNghiep = doanhNghiep.Id,
            TenDoanhNghiep = doanhNghiep.TenDoanhNghiep,
            Reused = false
        };
    }

    /// <summary>
    /// Cập nhật thông tin HR/Mentor của đề xuất — dùng khi lúc gửi đề xuất chưa có thông tin
    /// (hoặc cần sửa mail): nhập bổ sung sau khi đã duyệt/tạo DN rồi mới cấp tài khoản đăng nhập.
    /// </summary>
    public async Task<DeXuatDoanhNghiepResponse> CapNhatThongTinHrMentorAsync(
        string maDeXuat,
        CapNhatThongTinHrMentorRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var deXuat = await _db.DeXuatDoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        if (deXuat.TrangThai == TrangThaiDeXuatDoanhNghiep.DaTuChoi)
            throw AppException.Conflict("Đề xuất đã bị từ chối nên không cập nhật được thông tin HR/Mentor.");

        var truoc = new
        {
            deXuat.HoTenHr, deXuat.EmailHr, deXuat.DienThoaiHr,
            deXuat.HoTenMentor, deXuat.EmailMentor, deXuat.DienThoaiMentor
        };

        deXuat.HoTenHr = ChuanHoa(request.HoTenHr) ?? string.Empty;
        deXuat.EmailHr = ChuanHoaEmail(request.EmailHr) ?? string.Empty;
        deXuat.DienThoaiHr = ChuanHoa(request.DienThoaiHr);
        deXuat.HoTenMentor = ChuanHoa(request.HoTenMentor);
        deXuat.EmailMentor = ChuanHoaEmail(request.EmailMentor);
        deXuat.DienThoaiMentor = ChuanHoa(request.DienThoaiMentor);
        deXuat.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DeXuatDoanhNghiep, deXuat.Id,
            moTa: "Cập nhật thông tin HR/Mentor để cấp tài khoản đăng nhập",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                deXuat.HoTenHr, deXuat.EmailHr, deXuat.DienThoaiHr,
                deXuat.HoTenMentor, deXuat.EmailMentor, deXuat.DienThoaiMentor,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(maDeXuat, cancellationToken);
    }

    public async Task<CapTaiKhoanDeXuatResponse> CapTaiKhoanAsync(
        string maDeXuat,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var deXuat = await _db.DeXuatDoanhNghieps
            .FirstOrDefaultAsync(d => d.Id == maDeXuat, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đề xuất doanh nghiệp.");

        if (string.IsNullOrWhiteSpace(deXuat.MaDoanhNghiep))
        {
            throw AppException.Conflict(
                "Đề xuất chưa tạo doanh nghiệp. Hãy tạo doanh nghiệp trước khi cấp tài khoản HR/Mentor.");
        }

        var maDoanhNghiep = deXuat.MaDoanhNghiep;
        var doanhNghiep = await _db.DoanhNghieps.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

        var emailHr = ChuanHoaEmail(deXuat.EmailHr) ?? string.Empty;
        var emailMentor = ChuanHoaEmail(deXuat.EmailMentor);

        // Chua co thong tin HR/Mentor (gop y 24/12/2026: khong bat buoc cung cap) -> khong cap tai khoan nao,
        // khong tao ho so mentor gia; doanh nghiep van hoat dong binh thuong.
        if (string.IsNullOrWhiteSpace(emailHr)
            && string.IsNullOrWhiteSpace(emailMentor)
            && string.IsNullOrWhiteSpace(deXuat.HoTenMentor))
        {
            return new CapTaiKhoanDeXuatResponse
            {
                MaDeXuat = deXuat.Id,
                MaDoanhNghiep = maDoanhNghiep,
                MatKhauBanDau = null,
                CanhBao = "Đề xuất chưa có thông tin HR/Mentor nên chưa cấp được tài khoản nào. "
                          + "Doanh nghiệp vẫn hoạt động bình thường; bấm nút nhập thông tin HR/Mentor trong chi tiết đề xuất, lưu lại rồi cấp tài khoản.",
                TaiKhoanDaTao = new List<TaiKhoanNhanVienDnDaCap>()
            };
        }
        var cungEmail = !string.IsNullOrWhiteSpace(emailMentor)
                        && string.Equals(emailMentor, emailHr, StringComparison.OrdinalIgnoreCase);
        var mentorThieuEmail = string.IsNullOrWhiteSpace(emailMentor);

        // Danh sách email đăng nhập sẽ cấp (mentor thiếu email thì không cấp tài khoản đăng nhập).
        var cacEmailDangNhap = new List<string>();
        if (!string.IsNullOrWhiteSpace(emailHr)) cacEmailDangNhap.Add(emailHr);
        if (!string.IsNullOrWhiteSpace(emailMentor) && !cacEmailDangNhap.Contains(emailMentor)) cacEmailDangNhap.Add(emailMentor);

        // Chặn cấp trùng: email đã thuộc tài khoản của chính DN này → "đã cấp"; thuộc nơi khác → nêu rõ email.
        foreach (var email in cacEmailDangNhap)
        {
            var nguoiDungTonTai = await _db.NguoiDungs.AsNoTracking()
                .Include(n => n.NhanVienDn)
                .FirstOrDefaultAsync(n => n.Email == email, cancellationToken);
            if (nguoiDungTonTai is null) continue;

            if (nguoiDungTonTai.NhanVienDn is not null
                && nguoiDungTonTai.NhanVienDn.MaDoanhNghiep == maDoanhNghiep)
            {
                throw AppException.Conflict($"Đã cấp tài khoản cho email {email} của doanh nghiệp này.");
            }

            throw AppException.Conflict($"Email {email} đã thuộc tài khoản khác.");
        }

        var maGiaoVuCap = await NhanVienDnAccountHelper.LayMaGiaoVuCapAsync(_db, _currentUser, cancellationToken);
        var matKhauHash = BCrypt.Net.BCrypt.HashPassword(MatKhauMacDinh);

        var daTao = new List<(NguoiDung NguoiDung, NhanVienDn NhanVien, bool GuiMail)>();
        string? canhBao = null;

        void ThemTaiKhoanLogin(string hoTen, string email, string? dienThoai, string vaiTroNoiBo)
        {
            var (nguoiDung, nhanVien) = NhanVienDnAccountHelper.TaoTaiKhoanNhanVienDn(
                hoTen, email, dienThoai, vaiTroNoiBo, maDoanhNghiep, matKhauHash, maGiaoVuCap);
            _db.NguoiDungs.Add(nguoiDung);
            _db.NhanVienDns.Add(nhanVien);
            daTao.Add((nguoiDung, nhanVien, true));
        }

        if (cungEmail)
        {
            ThemTaiKhoanLogin(
                deXuat.HoTenHr,
                emailHr,
                deXuat.DienThoaiHr ?? deXuat.DienThoaiMentor,
                VaiTroNoiBo.CaHai);
            canhBao = "Người này giữ cả vai trò HR và Mentor — hệ thống chỉ cấp 1 tài khoản CaHai."
                      + " Vui lòng thông báo cho người dùng rõ vai trò kép này.";
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(emailHr))
            {
                ThemTaiKhoanLogin(deXuat.HoTenHr, emailHr, deXuat.DienThoaiHr, VaiTroNoiBo.Hr);
            }

            if (!string.IsNullOrWhiteSpace(emailMentor))
            {
                ThemTaiKhoanLogin(
                    deXuat.HoTenMentor ?? emailMentor,
                    emailMentor,
                    deXuat.DienThoaiMentor,
                    VaiTroNoiBo.Mentor);
            }
            else
            {
                // Mentor chưa có email: hồ sơ mentor chưa đăng nhập được, đúng pattern import phiên
                // (nguoi_dung với mat_khau_hash = NULL + email tạm nội bộ).
                var now = DateTime.UtcNow;
                var emailTam = $"mentor-{Guid.NewGuid():N}@ojt.local";
                var nguoiDungMentor = new NguoiDung
                {
                    HoTen = string.IsNullOrWhiteSpace(deXuat.HoTenMentor) ? "Mentor" : deXuat.HoTenMentor.Trim(),
                    Email = emailTam,
                    VaiTro = VaiTro.NhanVienDN,
                    MatKhauHash = null,
                    PhaiDoiMatKhau = false,
                    SoDienThoai = ChuanHoa(deXuat.DienThoaiMentor),
                    TrangThai = TrangThaiNguoiDung.HoatDong,
                    MaGiaoVuCap = maGiaoVuCap,
                    NgayCapTaiKhoan = DateOnly.FromDateTime(now),
                    NgayTao = now
                };
                var nhanVienMentor = new NhanVienDn
                {
                    MaDoanhNghiep = maDoanhNghiep,
                    MaNguoiDung = nguoiDungMentor.Id,
                    NguoiDung = nguoiDungMentor,
                    VaiTroNoiBo = VaiTroNoiBo.Mentor
                };
                _db.NguoiDungs.Add(nguoiDungMentor);
                _db.NhanVienDns.Add(nhanVienMentor);
                daTao.Add((nguoiDungMentor, nhanVienMentor, false));

                canhBao = "Mentor chưa có email — đã tạo hồ sơ mentor chưa đăng nhập được"
                          + " (chưa cấp mật khẩu). Bổ sung email để cấp tài khoản Mentor khi có thông tin.";
            }
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            foreach (var entry in _db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                entry.State = EntityState.Detached;

            throw AppException.Conflict("Email HR/Mentor đã thuộc tài khoản khác.");
        }

        var ketQua = new CapTaiKhoanDeXuatResponse
        {
            MaDeXuat = deXuat.Id,
            MaDoanhNghiep = maDoanhNghiep,
            MatKhauBanDau = MatKhauMacDinh,
            CanhBao = canhBao
        };

        foreach (var (nguoiDung, nhanVien, guiMail) in daTao)
        {
            await _audit.GhiAsync(
                HanhDong.Them, TenBang.NguoiDung, nguoiDung.Id,
                moTa: "Cấp tài khoản nhân viên doanh nghiệp từ đề xuất",
                giaTriMoi: new
                {
                    nguoiDung.Email,
                    nguoiDung.HoTen,
                    nguoiDung.VaiTro,
                    VaiTroNoiBo = nhanVien.VaiTroNoiBo,
                    MaDoanhNghiep = maDoanhNghiep,
                    CoMatKhauDangNhap = nguoiDung.MatKhauHash is not null,
                    VaiTroChinh = _currentUser.VaiTro,
                    VaiTroThaoTac = VaiTroQuanLy
                },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            var daGuiMail = false;
            if (guiMail)
            {
                daGuiMail = await NhanVienDnAccountHelper.GuiMailTaiKhoanAsync(
                    _email, nguoiDung.Email, nguoiDung.HoTen, MatKhauMacDinh,
                    doanhNghiep.TenDoanhNghiep, cancellationToken, _publicBaseUrl);
            }

            ketQua.TaiKhoanDaTao.Add(new TaiKhoanNhanVienDnDaCap
            {
                MaNguoiDung = nguoiDung.Id,
                Email = nguoiDung.Email,
                HoTen = nguoiDung.HoTen,
                VaiTroNoiBo = nhanVien.VaiTroNoiBo,
                DaGuiMail = daGuiMail
            });
        }

        return ketQua;
    }

    /// <summary>
    /// Cấp tài khoản HR/Mentor hàng loạt cho các DN đã tick chọn: tìm đề xuất đã tạo DN tương ứng
    /// và gọi lại CapTaiKhoanAsync từng đề xuất (đủ audit + mail tài khoản + mật khẩu mặc định).
    /// DN đã có tài khoản (409) được đánh dấu «đã cấp», không làm hỏng các DN còn lại.
    /// </summary>
    public async Task<CapTaiKhoanHangLoatResponse> CapTaiKhoanHangLoatAsync(
        CapTaiKhoanHangLoatRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var maDn = (request.MaDoanhNghips ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        static AppException Loi422(string message) => new(message, 422,
            new Dictionary<string, string[]> { ["maDoanhNghips"] = new[] { message } });
        if (maDn.Count == 0) throw Loi422("Chọn ít nhất một doanh nghiệp.");
        if (maDn.Count > 100) throw Loi422("Mỗi lần cấp tối đa 100 doanh nghiệp.");

        var deXuats = await _db.DeXuatDoanhNghieps.AsNoTracking()
            .Where(d => d.MaDoanhNghiep != null && maDn.Contains(d.MaDoanhNghiep))
            .OrderByDescending(d => d.NgayTao)
            .ToListAsync(cancellationToken);
        var tenDn = await _db.DoanhNghieps.AsNoTracking()
            .Where(d => maDn.Contains(d.Id))
            .Select(d => new { d.Id, d.TenDoanhNghiep })
            .ToListAsync(cancellationToken);
        var tenTheoMa = tenDn.ToDictionary(d => d.Id, d => d.TenDoanhNghiep, StringComparer.OrdinalIgnoreCase);

        var ketQua = new CapTaiKhoanHangLoatResponse { TongSo = maDn.Count };
        foreach (var id in maDn)
        {
            var item = new KetQuaCapTaiKhoanHangLoatItem
            {
                MaDoanhNghiep = id,
                TenDoanhNghiep = tenTheoMa.TryGetValue(id, out var ten) ? ten : id
            };
            // Ưu tiên đề xuất có thông tin HR/Mentor để cấp được nhiều tài khoản nhất.
            var deXuat = deXuats
                .Where(d => string.Equals(d.MaDoanhNghiep, id, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(d => !string.IsNullOrWhiteSpace(d.EmailHr) || !string.IsNullOrWhiteSpace(d.EmailMentor))
                .FirstOrDefault();
            if (deXuat is null)
            {
                item.TrangThai = "KhongCoDeXuat";
                item.Loi = "Doanh nghiệp không có đề xuất gắn với tài khoản HR/Mentor (thêm nhân viên trực tiếp trên màn Doanh nghiệp).";
                ketQua.SoLoi++;
                ketQua.KetQua.Add(item);
                continue;
            }
            try
            {
                var cap = await CapTaiKhoanAsync(deXuat.Id, cancellationToken);
                item.CanhBao = cap.CanhBao;
                item.TaiKhoanDaTao = cap.TaiKhoanDaTao;
                if (cap.TaiKhoanDaTao.Count > 0)
                {
                    item.ThanhCong = true;
                    item.TrangThai = "DaCap";
                    item.MatKhauBanDau = cap.MatKhauBanDau;
                    ketQua.SoDaCap++;
                    ketQua.MatKhauBanDau ??= cap.MatKhauBanDau;
                }
                else
                {
                    item.TrangThai = "ChuaCoThongTin";
                    item.Loi = cap.CanhBao;
                    ketQua.SoBoQua++;
                }
            }
            catch (AppException ex) when (ex.StatusCode == 409)
            {
                item.TrangThai = "DaCoTaiKhoan";
                item.Loi = ex.Message;
                ketQua.SoBoQua++;
            }
            catch (AppException ex)
            {
                item.TrangThai = "Loi";
                item.Loi = ex.Message;
                ketQua.SoLoi++;
            }
            ketQua.KetQua.Add(item);
        }
        return ketQua;
    }

    private static DeXuatDoanhNghiepResponse Map(DeXuatDoanhNghiep d) => new()
    {
        MaDeXuat = d.Id,
        MaNguoiDeXuat = d.MaNguoiDeXuat,
        HoTenNguoiDeXuat = d.NguoiDeXuat?.HoTen,
        TenDoanhNghiep = d.TenDoanhNghiep,
        MaSoThue = d.MaSoThue,
        DiaChi = d.DiaChi,
        EmailLienHe = d.EmailLienHe,
        DienThoaiLienHe = d.DienThoaiLienHe,
        NguoiLienHe = d.NguoiLienHe,
        Website = d.Website,
        HoTenHr = d.HoTenHr,
        EmailHr = d.EmailHr,
        DienThoaiHr = d.DienThoaiHr,
        HoTenMentor = d.HoTenMentor,
        EmailMentor = d.EmailMentor,
        DienThoaiMentor = d.DienThoaiMentor,
        SoSvDuKien = d.SoSvDuKien,
        GhiChu = d.GhiChu,
        TrangThai = d.TrangThai,
        MaNguoiDuyet = d.MaNguoiDuyet,
        HoTenNguoiDuyet = d.NguoiDuyet?.HoTen,
        NgayDuyet = d.NgayDuyet,
        LyDoTuChoi = d.LyDoTuChoi,
        MaDoanhNghiep = d.MaDoanhNghiep,
        TenDoanhNghiepDaTao = d.DoanhNghiep?.TenDoanhNghiep,
        NgayTao = d.NgayTao
    };
}
