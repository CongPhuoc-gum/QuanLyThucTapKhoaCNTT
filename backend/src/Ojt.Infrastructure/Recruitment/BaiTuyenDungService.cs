using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>Nghiệp vụ bài tuyển dụng: DN đăng – Trưởng bộ môn duyệt – SV xem (P2.2, P2.3).</summary>
public class BaiTuyenDungService : IBaiTuyenDungService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;

    public BaiTuyenDungService(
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

    private async Task ThongBaoChoDoanhNghiepAsync(
        string maDoanhNghiep,
        string loaiSuKien,
        string tieuDe,
        string noiDung,
        string? urlDiDen,
        CancellationToken cancellationToken)
    {
        var maNguoiDungs = await _db.NhanVienDns.AsNoTracking()
            .Where(x => x.MaDoanhNghiep == maDoanhNghiep && x.MaNguoiDung != null)
            .Select(x => x.MaNguoiDung!)
            .ToListAsync(cancellationToken);

        await _notifier.GuiNhieuAsync(
            maNguoiDungs, loaiSuKien, tieuDe, noiDung, urlDiDen, guiMail: true, cancellationToken);
    }

    // LaQuanLy (Admin/GiaoVu) chỉ dùng cho xem/đóng/xoá bài — KHÔNG dùng để duyệt/trả bài.
    private bool LaQuanLy => _currentUser.IsInRole(VaiTro.Admin) || _currentUser.IsInRole(VaiTro.GiaoVu);

    // Helper riêng cho duyệt/trả bài: Trưởng bộ môn (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    private string? VaiTroDuyetTin => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private bool LaNguoiDuyetTin => VaiTroDuyetTin is not null;

    private void YeuCauQuyenDuyetTin()
    {
        if (!LaNguoiDuyetTin)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được duyệt/trả bài tuyển dụng.");
    }

    private bool LaDoanhNghiep => _currentUser.IsInRole(VaiTro.NhanVienDN);

    /// <summary>Doanh nghiệp của nhân viên đang đăng nhập (null nếu tài khoản chưa gắn DN).</summary>
    private Task<string?> LayMaDoanhNghiepCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .Where(x => x.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(x => (string?)x.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

    private Task<NhanVienDn?> LayNhanVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

    public async Task<PagedResult<BaiTuyenDungResponse>> DanhSachAsync(BaiTuyenDungQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.BaiTuyenDungs.AsNoTracking().AsQueryable();

        // DataScope: DN chỉ thấy bài của mình, SV chỉ thấy bài đã duyệt và còn tuyển
        if (LaDoanhNghiep && !LaQuanLy)
        {
            var maDn = await LayMaDoanhNghiepCuaToiAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(maDn))
                return new PagedResult<BaiTuyenDungResponse> { Items = Array.Empty<BaiTuyenDungResponse>(), Page = page, PageSize = pageSize };

            q = q.Where(b => b.MaDoanhNghiep == maDn);
        }
        else if (_currentUser.IsInRole(VaiTro.SinhVien) && !LaQuanLy)
        {
            q = q.Where(b => b.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet
                             && b.TrangThaiTuyen == TrangThaiTuyen.DangTuyen);
        }

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(b => b.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.MaDoanhNghiep))
            q = q.Where(b => b.MaDoanhNghiep == query.MaDoanhNghiep);

        if (!string.IsNullOrWhiteSpace(query.MaNganh))
            q = q.Where(b => b.MaNganh == query.MaNganh);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiDuyet))
            q = q.Where(b => b.TrangThaiDuyet == query.TrangThaiDuyet);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiTuyen))
            q = q.Where(b => b.TrangThaiTuyen == query.TrangThaiTuyen);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(b => b.TenViTri.ToLower().Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(b => b.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BaiTuyenDungResponse
            {
                MaBai = b.Id,
                MaDot = b.MaDot,
                TenDot = b.DotOjt != null ? b.DotOjt.TenDot : null,
                MaDoanhNghiep = b.MaDoanhNghiep,
                TenDoanhNghiep = b.DoanhNghiep != null ? b.DoanhNghiep.TenDoanhNghiep : null,
                MaHrPhuTrach = b.MaHrPhuTrach,
                TenHrPhuTrach = b.HrPhuTrach != null && b.HrPhuTrach.NguoiDung != null
                    ? b.HrPhuTrach.NguoiDung.HoTen : null,
                MaNganh = b.MaNganh,
                TenNganh = b.Nganh != null ? b.Nganh.TenNganh : null,
                TenViTri = b.TenViTri,
                MoTaCongViec = b.MoTaCongViec,
                YeuCauChung = b.YeuCauChung,
                SoLuong = b.SoLuong,
                SoLuongConLai = b.SoLuongConLai,
                PhienBan = b.PhienBan,
                HanNopUngTuyen = b.HanNopUngTuyen,
                HanUngTuyenDot = b.DotOjt != null ? b.DotOjt.HanUngTuyen : null,
                DiaDiem = b.DiaDiem,
                LoaiHinhLamViec = b.LoaiHinhLamViec,
                MucHoTro = b.MucHoTro,
                SoNamKinhNghiemToiThieu = b.SoNamKinhNghiemToiThieu,
                MoTaKinhNghiem = b.MoTaKinhNghiem,
                TrangThaiDuyet = b.TrangThaiDuyet,
                NguoiDuyet = b.NguoiDuyet,
                TenNguoiDuyet = b.NguoiDuyet == null
                    ? null
                    : _db.NguoiDungs.Where(n => n.Id == b.NguoiDuyet).Select(n => n.HoTen).FirstOrDefault(),
                NgayDuyet = b.NgayDuyet,
                LyDoTraVe = b.LyDoTraVe,
                TrangThaiTuyen = b.TrangThaiTuyen,
                CanPhongVan = b.CanPhongVan,
                SoHoSoUngTuyen = _db.HoSoUngTuyens.Count(h => h.MaBai == b.Id),
                YeuCauKyNangs = b.YeuCauKyNangs
                    .Select(k => new YeuCauKyNangResponse
                    {
                        MaDanhMucKyNang = k.MaDanhMucKyNang,
                        TenKyNang = k.DanhMucKyNang != null ? k.DanhMucKyNang.TenKyNang : null,
                        MucDoToiThieu = k.MucDoToiThieu,
                        BatBuoc = k.BatBuoc
                    })
                    .ToList(),
                YeuCauNgoaiNgus = b.YeuCauNgoaiNgus
                    .Select(n => new YeuCauNgoaiNguResponse
                    {
                        NgonNgu = n.NgonNgu,
                        DiemToiThieu = n.DiemToiThieu,
                        CapDoToiThieu = n.CapDoToiThieu,
                        BatBuoc = n.BatBuoc
                    })
                    .ToList(),
                NgayTao = b.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<BaiTuyenDungResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<BaiTuyenDungResponse> ChiTietAsync(string maBai, CancellationToken cancellationToken = default)
    {
        var bai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DoanhNghiep)
            .Include(b => b.DotOjt)
            .Include(b => b.HrPhuTrach).ThenInclude(n => n!.NguoiDung)
            .Include(b => b.Nganh)
            .Include(b => b.YeuCauKyNangs).ThenInclude(k => k.DanhMucKyNang)
            .Include(b => b.YeuCauNgoaiNgus)
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        await KiemTraQuyenXemAsync(bai, cancellationToken);

        return Map(
            bai,
            await _db.HoSoUngTuyens.CountAsync(h => h.MaBai == maBai, cancellationToken),
            bai.NguoiDuyet == null
                ? null
                : await _db.NguoiDungs.AsNoTracking()
                    .Where(n => n.Id == bai.NguoiDuyet)
                    .Select(n => n.HoTen)
                    .FirstOrDefaultAsync(cancellationToken));
    }

    public async Task<BaiTuyenDungResponse> TaoAsync(TaoBaiTuyenDungRequest request, CancellationToken cancellationToken = default)
    {
        var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken);
        if (nhanVien is null)
            throw AppException.Forbidden("Tài khoản chưa được gắn với doanh nghiệp nào.");

        if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ nhân viên HR của doanh nghiệp được đăng bài tuyển dụng.");

        var maDn = nhanVien.MaDoanhNghiep;

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể đăng bài tuyển dụng.");

        await KiemTraKyNangAsync(request.YeuCauKyNangs, cancellationToken);
        var maNganh = await KiemTraNganhAsync(request.MaNganh, cancellationToken);

        var bai = new BaiTuyenDung
        {
            MaDot = dot.Id,
            MaDoanhNghiep = maDn,
            MaHrPhuTrach = nhanVien.Id,
            MaNganh = maNganh,
            TenViTri = request.TenViTri.Trim(),
            MoTaCongViec = request.MoTaCongViec,
            YeuCauChung = request.YeuCauChung,
            SoLuong = request.SoLuong,
            SoLuongConLai = request.SoLuong,
            PhienBan = 0,
            HanNopUngTuyen = request.HanNopUngTuyen,
            DiaDiem = request.DiaDiem,
            LoaiHinhLamViec = request.LoaiHinhLamViec,
            MucHoTro = request.MucHoTro,
            SoNamKinhNghiemToiThieu = request.SoNamKinhNghiemToiThieu,
            MoTaKinhNghiem = request.MoTaKinhNghiem,
            TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet,
            TrangThaiTuyen = TrangThaiTuyen.DangTuyen,
            CanPhongVan = request.CanPhongVan
        };

        ThemYeuCau(bai, request);

        _db.BaiTuyenDungs.Add(bai);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.BaiTuyenDung, bai.Id,
            moTa: $"Đăng bài tuyển dụng {bai.TenViTri}",
            giaTriMoi: new { bai.TenViTri, bai.SoLuong, bai.MaDoanhNghiep, bai.MaDot },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bai.Id, cancellationToken);
    }

    public async Task<BaiTuyenDungResponse> SuaAsync(string maBai, SuaBaiTuyenDungRequest request, CancellationToken cancellationToken = default)
    {
        var bai = await _db.BaiTuyenDungs
            .Include(b => b.YeuCauKyNangs)
            .Include(b => b.YeuCauNgoaiNgus)
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        await KiemTraQuyenQuanLyBaiAsync(bai, cancellationToken);

        if (bai.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Bài đã được duyệt, không sửa được. Hãy đề nghị Trưởng bộ môn trả về.");

        if (bai.MaDot != request.MaDot)
        {
            var dot = await _db.DotOjts.AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

            if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
                throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể chuyển bài sang đợt này.");

            bai.MaDot = dot.Id;
        }

        await KiemTraKyNangAsync(request.YeuCauKyNangs, cancellationToken);
        var maNganhSua = await KiemTraNganhAsync(request.MaNganh, cancellationToken);

        var soDaTuyen = bai.SoLuong - bai.SoLuongConLai;
        if (request.SoLuong < soDaTuyen)
            throw AppException.Conflict($"Đã tiếp nhận {soDaTuyen} sinh viên, số lượng mới không được nhỏ hơn.");

        var truoc = new { bai.TenViTri, bai.SoLuong, bai.SoLuongConLai, bai.TrangThaiDuyet };

        bai.TenViTri = request.TenViTri.Trim();
        bai.MaNganh = maNganhSua;
        bai.MoTaCongViec = request.MoTaCongViec;
        bai.YeuCauChung = request.YeuCauChung;
        bai.SoLuong = request.SoLuong;
        bai.SoLuongConLai = request.SoLuong - soDaTuyen;
        bai.HanNopUngTuyen = request.HanNopUngTuyen;
        bai.DiaDiem = request.DiaDiem;
        bai.LoaiHinhLamViec = request.LoaiHinhLamViec;
        bai.MucHoTro = request.MucHoTro;
        bai.SoNamKinhNghiemToiThieu = request.SoNamKinhNghiemToiThieu;
        bai.MoTaKinhNghiem = request.MoTaKinhNghiem;
        bai.CanPhongVan = request.CanPhongVan;

        // Sửa xong thì quay lại chờ duyệt (kể cả bài từng bị trả về)
        bai.TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet;
        bai.LyDoTraVe = null;
        bai.NguoiDuyet = null;
        bai.NgayDuyet = null;

        ThayYeuCau(bai, request);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiTuyenDung, bai.Id,
            moTa: "Cập nhật bài tuyển dụng",
            giaTriCu: truoc,
            giaTriMoi: new { bai.TenViTri, bai.SoLuong, bai.SoLuongConLai, bai.TrangThaiDuyet },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(bai.Id, cancellationToken);
    }

    public async Task<BaiTuyenDungResponse> DuyetAsync(string maBai, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyetTin();

        var bai = await _db.BaiTuyenDungs.FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (bai.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Bài tuyển dụng đã được duyệt.");

        bai.TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.DaDuyet;
        bai.NguoiDuyet = _currentUser.MaNguoiDung;
        bai.NgayDuyet = DateTime.UtcNow;
        bai.LyDoTraVe = null;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiTuyenDung, bai.Id,
            moTa: "Duyệt bài tuyển dụng",
            giaTriCu: new { TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.ChoDuyet },
            giaTriMoi: new { bai.TrangThaiDuyet, bai.NguoiDuyet, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroDuyetTin },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoChoDoanhNghiepAsync(
            bai.MaDoanhNghiep,
            LoaiSuKienThongBao.BaiTuyenDungDuyet,
            "Bài tuyển dụng đã được duyệt",
            $"Bài tuyển dụng \"{bai.TenViTri}\" đã được duyệt và hiển thị cho sinh viên.",
            $"/bai-tuyen-dung/{bai.Id}",
            cancellationToken);

        return await ChiTietAsync(bai.Id, cancellationToken);
    }

    public async Task<BaiTuyenDungResponse> TraVeAsync(string maBai, TraVeBaiTuyenDungRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyetTin();

        var bai = await _db.BaiTuyenDungs.FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (bai.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.TraVe)
            throw AppException.Conflict("Bài tuyển dụng đã ở trạng thái trả về.");

        bai.TrangThaiDuyet = TrangThaiDuyetBaiTuyenDung.TraVe;
        bai.NguoiDuyet = _currentUser.MaNguoiDung;
        bai.NgayDuyet = DateTime.UtcNow;
        bai.LyDoTraVe = request.LyDo.Trim();

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiTuyenDung, bai.Id,
            moTa: "Trả bài tuyển dụng về doanh nghiệp",
            giaTriMoi: new { bai.TrangThaiDuyet, bai.LyDoTraVe, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroDuyetTin },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoChoDoanhNghiepAsync(
            bai.MaDoanhNghiep,
            LoaiSuKienThongBao.BaiTuyenDungTraVe,
            "Bài tuyển dụng bị trả về",
            $"Bài tuyển dụng \"{bai.TenViTri}\" bị trả về. Lý do: {bai.LyDoTraVe}",
            $"/bai-tuyen-dung/{bai.Id}",
            cancellationToken);

        return await ChiTietAsync(bai.Id, cancellationToken);
    }

    public async Task<BaiTuyenDungResponse> DongAsync(string maBai, CancellationToken cancellationToken = default)
    {
        var bai = await _db.BaiTuyenDungs.FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        await KiemTraQuyenQuanLyBaiAsync(bai, cancellationToken);

        if (bai.TrangThaiTuyen == TrangThaiTuyen.DaDong)
            throw AppException.Conflict("Bài tuyển dụng đã đóng.");

        if (bai.TrangThaiDuyet != TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Chỉ đóng được bài đã được duyệt.");

        if (!LaQuanLy && bai.SoLuongConLai > 0)
            throw AppException.Conflict(
                $"Bài tuyển dụng còn {bai.SoLuongConLai} chỉ tiêu chưa tuyển đủ. Doanh nghiệp chỉ đóng được khi đã tuyển đủ số lượng; cần dừng sớm thì liên hệ giáo vụ.");

        bai.TrangThaiTuyen = TrangThaiTuyen.DaDong;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BaiTuyenDung, bai.Id,
            moTa: "Đóng bài tuyển dụng",
            giaTriCu: new { TrangThaiTuyen = TrangThaiTuyen.DangTuyen },
            giaTriMoi: new { bai.TrangThaiTuyen },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        if (LaQuanLy)
        {
            await ThongBaoChoDoanhNghiepAsync(
                bai.MaDoanhNghiep,
                LoaiSuKienThongBao.HeThong,
                "Bài tuyển dụng đã bị đóng",
                $"Bài tuyển dụng \"{bai.TenViTri}\" đã bị giáo vụ/admin đóng.",
                $"/bai-tuyen-dung/{bai.Id}",
                cancellationToken);
        }

        return await ChiTietAsync(bai.Id, cancellationToken);
    }

    public async Task XoaAsync(string maBai, CancellationToken cancellationToken = default)
    {
        var bai = await _db.BaiTuyenDungs.FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        await KiemTraQuyenQuanLyBaiAsync(bai, cancellationToken);

        if (bai.TrangThaiDuyet == TrangThaiDuyetBaiTuyenDung.DaDuyet)
            throw AppException.Conflict("Bài đã được duyệt và hiển thị cho sinh viên, không thể xoá. Hãy đóng bài.");

        var soHoSo = await _db.HoSoUngTuyens.CountAsync(h => h.MaBai == maBai, cancellationToken);
        if (soHoSo > 0)
            throw AppException.Conflict($"Bài tuyển dụng đang có {soHoSo} hồ sơ ứng tuyển, không thể xoá.");

        bai.DaXoa = true;
        bai.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.BaiTuyenDung, bai.Id,
            moTa: "Xoá mềm bài tuyển dụng",
            giaTriCu: new { bai.TenViTri, bai.MaDoanhNghiep },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task<List<DanhMucKyNangResponse>> DanhSachKyNangAsync(CancellationToken cancellationToken = default)
        => await _db.DanhMucKyNangs.AsNoTracking()
            .Where(k => k.DangHoatDong)
            .OrderBy(k => k.NhomKyNang).ThenBy(k => k.TenKyNang)
            .Select(k => new DanhMucKyNangResponse
            {
                MaDanhMucKyNang = k.Id,
                TenKyNang = k.TenKyNang,
                NhomKyNang = k.NhomKyNang,
                MoTa = k.MoTa
            })
            .ToListAsync(cancellationToken);

    // -----------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -----------------------------------------------------------------------
    private async Task KiemTraQuyenXemAsync(BaiTuyenDung bai, CancellationToken cancellationToken)
    {
        if (LaQuanLy) return;

        if (LaDoanhNghiep)
        {
            var maDn = await LayMaDoanhNghiepCuaToiAsync(cancellationToken);
            // Truy cập chéo doanh nghiệp: trả 404 (AGENTS.md mục 7)
            if (maDn != bai.MaDoanhNghiep)
                throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");
            return;
        }

        // Sinh viên chỉ xem bài đã duyệt và còn tuyển
        if (bai.TrangThaiDuyet != TrangThaiDuyetBaiTuyenDung.DaDuyet
            || bai.TrangThaiTuyen != TrangThaiTuyen.DangTuyen)
            throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");
    }

    private async Task KiemTraQuyenQuanLyBaiAsync(BaiTuyenDung bai, CancellationToken cancellationToken)
    {
        if (LaQuanLy) return;

        var nhanVien = await LayNhanVienCuaToiAsync(cancellationToken);
        if (nhanVien is null || nhanVien.MaDoanhNghiep != bai.MaDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ nhân viên HR của doanh nghiệp được sửa/đóng bài tuyển dụng.");
    }

    /// <summary>Ngành tuyển dụng tùy chọn: trống = mọi ngành; có giá trị thì phải tồn tại trong danh mục nganh.</summary>
    private async Task<string?> KiemTraNganhAsync(string? maNganh, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(maNganh)) return null;
        var tonTai = await _db.Nganhs.AsNoTracking().AnyAsync(n => n.Id == maNganh, cancellationToken);
        if (!tonTai)
        {
            throw new AppException(
                "Ngành tuyển dụng không hợp lệ.",
                422,
                new Dictionary<string, string[]> { ["maNganh"] = new[] { "Không tìm thấy ngành trong danh mục của trường." } });
        }
        return maNganh;
    }

    private async Task KiemTraKyNangAsync(List<YeuCauKyNangRequest> yeuCau, CancellationToken cancellationToken)
    {
        if (yeuCau.Count == 0) return;

        var maCanCo = yeuCau.Select(x => x.MaDanhMucKyNang).Distinct().ToList();
        var maCoThat = await _db.DanhMucKyNangs.AsNoTracking()
            .Where(k => maCanCo.Contains(k.Id))
            .Select(k => k.Id)
            .ToListAsync(cancellationToken);

        var maKhongCo = maCanCo.Except(maCoThat).ToList();
        if (maKhongCo.Count == 0) return;

        throw new AppException(
            "Danh mục kỹ năng không hợp lệ.",
            422,
            new Dictionary<string, string[]>
            {
                ["yeuCauKyNangs"] = new[] { "Không tìm thấy danh mục kỹ năng: " + string.Join(", ", maKhongCo) }
            });
    }

    private static void ThemYeuCau(BaiTuyenDung bai, TaoBaiTuyenDungRequest request)
    {
        foreach (var k in request.YeuCauKyNangs)
        {
            bai.YeuCauKyNangs.Add(new YeuCauKyNang
            {
                MaBai = bai.Id,
                MaDanhMucKyNang = k.MaDanhMucKyNang,
                MucDoToiThieu = k.MucDoToiThieu,
                BatBuoc = k.BatBuoc
            });
        }

        foreach (var n in request.YeuCauNgoaiNgus)
        {
            bai.YeuCauNgoaiNgus.Add(new YeuCauNgoaiNgu
            {
                MaBai = bai.Id,
                NgonNgu = n.NgonNgu.Trim(),
                DiemToiThieu = n.DiemToiThieu,
                CapDoToiThieu = n.CapDoToiThieu,
                BatBuoc = n.BatBuoc
            });
        }
    }

    /// <summary>Xoá mềm yêu cầu cũ rồi thêm yêu cầu mới (giữ lịch sử theo quy ước soft delete).</summary>
    private static void ThayYeuCau(BaiTuyenDung bai, TaoBaiTuyenDungRequest request)
    {
        var now = DateTime.UtcNow;

        foreach (var cu in bai.YeuCauKyNangs)
        {
            cu.DaXoa = true;
            cu.NgaySua = now;
        }

        foreach (var cu in bai.YeuCauNgoaiNgus)
        {
            cu.DaXoa = true;
            cu.NgaySua = now;
        }

        foreach (var k in request.YeuCauKyNangs)
        {
            bai.YeuCauKyNangs.Add(new YeuCauKyNang
            {
                MaBai = bai.Id,
                MaDanhMucKyNang = k.MaDanhMucKyNang,
                MucDoToiThieu = k.MucDoToiThieu,
                BatBuoc = k.BatBuoc
            });
        }

        foreach (var n in request.YeuCauNgoaiNgus)
        {
            bai.YeuCauNgoaiNgus.Add(new YeuCauNgoaiNgu
            {
                MaBai = bai.Id,
                NgonNgu = n.NgonNgu.Trim(),
                DiemToiThieu = n.DiemToiThieu,
                CapDoToiThieu = n.CapDoToiThieu,
                BatBuoc = n.BatBuoc
            });
        }
    }

    private static BaiTuyenDungResponse Map(BaiTuyenDung b, int soHoSo, string? tenNguoiDuyet = null) => new()
    {
        MaBai = b.Id,
        MaDot = b.MaDot,
        TenDot = b.DotOjt?.TenDot,
        MaDoanhNghiep = b.MaDoanhNghiep,
        TenDoanhNghiep = b.DoanhNghiep?.TenDoanhNghiep,
        MaHrPhuTrach = b.MaHrPhuTrach,
        TenHrPhuTrach = b.HrPhuTrach?.NguoiDung?.HoTen,
        MaNganh = b.MaNganh,
        TenNganh = b.Nganh?.TenNganh,
        TenViTri = b.TenViTri,
        MoTaCongViec = b.MoTaCongViec,
        YeuCauChung = b.YeuCauChung,
        SoLuong = b.SoLuong,
        SoLuongConLai = b.SoLuongConLai,
        PhienBan = b.PhienBan,
        HanNopUngTuyen = b.HanNopUngTuyen,
        HanUngTuyenDot = b.DotOjt?.HanUngTuyen,
        DiaDiem = b.DiaDiem,
        LoaiHinhLamViec = b.LoaiHinhLamViec,
        MucHoTro = b.MucHoTro,
        SoNamKinhNghiemToiThieu = b.SoNamKinhNghiemToiThieu,
        MoTaKinhNghiem = b.MoTaKinhNghiem,
        TrangThaiDuyet = b.TrangThaiDuyet,
        NguoiDuyet = b.NguoiDuyet,
        TenNguoiDuyet = tenNguoiDuyet,
        NgayDuyet = b.NgayDuyet,
        LyDoTraVe = b.LyDoTraVe,
        TrangThaiTuyen = b.TrangThaiTuyen,
        CanPhongVan = b.CanPhongVan,
        SoHoSoUngTuyen = soHoSo,
        YeuCauKyNangs = b.YeuCauKyNangs.Select(k => new YeuCauKyNangResponse
        {
            MaDanhMucKyNang = k.MaDanhMucKyNang,
            TenKyNang = k.DanhMucKyNang?.TenKyNang,
            MucDoToiThieu = k.MucDoToiThieu,
            BatBuoc = k.BatBuoc
        }).ToList(),
        YeuCauNgoaiNgus = b.YeuCauNgoaiNgus.Select(n => new YeuCauNgoaiNguResponse
        {
            NgonNgu = n.NgonNgu,
            DiemToiThieu = n.DiemToiThieu,
            CapDoToiThieu = n.CapDoToiThieu,
            BatBuoc = n.BatBuoc
        }).ToList(),
        NgayTao = b.NgayTao
    };
}
