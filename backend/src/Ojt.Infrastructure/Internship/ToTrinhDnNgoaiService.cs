using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Tờ trình doanh nghiệp ngoài liên kết: sinh viên khai biểu mẫu, Trưởng bộ môn/Trưởng khoa duyệt;
/// khi duyệt thì gắn doanh nghiệp đã có hoặc tự tạo doanh nghiệp từ thông tin tờ trình (P3.6).
/// </summary>
public class ToTrinhDnNgoaiService : IToTrinhDnNgoaiService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public ToTrinhDnNgoaiService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private bool LaXemToanBo => VaiTro.DuocXemToanBo(_currentUser.CacVaiTro);

    // Duyệt tờ trình: Trưởng bộ môn / Trưởng khoa (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    // Kiểm cục bộ bằng IsInRole — không đụng helper VaiTro.LaQuanLyDaoTao dùng chung.
    private string? VaiTroDuyetToTrinh => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin);

    private bool LaNguoiDuyetToTrinh => VaiTroDuyetToTrinh is not null;

    // -------------------------------------------------------------------
    // Danh sách / chi tiết
    // -------------------------------------------------------------------
    public async Task<PagedResult<ToTrinhDnNgoaiResponse>> DanhSachAsync(
        ToTrinhDnNgoaiQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = await ApDungDataScopeAsync(_db.ToTrinhDoanhNghiepNgoais.AsNoTracking(), cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(t => t.MaDot == query.MaDot);

        if (!string.IsNullOrWhiteSpace(query.TrangThaiDuyet))
            q = q.Where(t => t.TrangThaiDuyet == query.TrangThaiDuyet);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(t => t.TenDoanhNghiep.ToLower().Contains(tk)
                             || (t.MaSoThue != null && t.MaSoThue.ToLower().Contains(tk))
                             || (t.SinhVien != null
                                 && (t.SinhVien.MaSoSinhVien.ToLower().Contains(tk)
                                     || t.SinhVien.NguoiDung.HoTen.ToLower().Contains(tk))));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderByDescending(t => t.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new ToTrinhDnNgoaiResponse
            {
                MaToTrinh = t.Id,
                MaSinhVien = t.MaSinhVien,
                MaSoSinhVien = t.SinhVien != null ? t.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = t.SinhVien != null ? t.SinhVien.NguoiDung.HoTen : null,
                MaDot = t.MaDot,
                TenDot = t.DotOjt != null ? t.DotOjt.TenDot : null,
                TenDoanhNghiep = t.TenDoanhNghiep,
                MaSoThue = t.MaSoThue,
                DiaChi = t.DiaChi,
                LinhVuc = t.LinhVuc,
                ViTriThucTap = t.ViTriThucTap,
                NguoiHuongDan = t.NguoiHuongDan,
                ChucVuNguoiHuongDan = t.ChucVuNguoiHuongDan,
                EmailNguoiHuongDan = t.EmailNguoiHuongDan,
                SoDienThoaiNguoiHuongDan = t.SoDienThoaiNguoiHuongDan,
                LyDoChon = t.LyDoChon,
                TrangThaiDuyet = t.TrangThaiDuyet,
                NguoiDuyet = t.NguoiDuyet,
                NgayDuyet = t.NgayDuyet,
                GhiChuKiemTra = t.GhiChuKiemTra,
                MaDoanhNghiep = t.MaDoanhNghiep,
                TenDoanhNghiepDaTao = t.DoanhNghiep != null ? t.DoanhNghiep.TenDoanhNghiep : null,
                NgayTao = t.NgayTao
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ToTrinhDnNgoaiResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ToTrinhDnNgoaiResponse> ChiTietAsync(string maToTrinh, CancellationToken cancellationToken = default)
    {
        var toTrinh = await _db.ToTrinhDoanhNghiepNgoais.AsNoTracking()
            .Include(t => t.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(t => t.DotOjt)
            .Include(t => t.DoanhNghiep)
            .FirstOrDefaultAsync(t => t.Id == maToTrinh, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        await KiemTraQuyenXemAsync(toTrinh, cancellationToken);

        return Map(toTrinh);
    }

    // -------------------------------------------------------------------
    // SV tạo / sửa / xoá
    // -------------------------------------------------------------------
    public async Task<ToTrinhDnNgoaiResponse> TaoAsync(
        TaoToTrinhDnNgoaiRequest request,
        CancellationToken cancellationToken = default)
    {
        var maSinhVien = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        if (dot.TrangThai is TrangThaiDotOjt.DaKetThuc or TrangThaiDotOjt.DaKhoa)
            throw AppException.Conflict("Đợt thực tập đã kết thúc, không thể nộp tờ trình.");

        // Mỗi SV chỉ có một tờ trình đang chờ/đã duyệt trong cùng một đợt
        var daCo = await _db.ToTrinhDoanhNghiepNgoais
            .AnyAsync(t => t.MaSinhVien == maSinhVien
                           && t.MaDot == dot.Id
                           && t.TrangThaiDuyet != TrangThaiDuyetToTrinh.TuChoi,
                cancellationToken);

        if (daCo)
            throw AppException.Conflict("Bạn đã có tờ trình doanh nghiệp ngoài cho đợt này.");

        var toTrinh = new ToTrinhDoanhNghiepNgoai
        {
            MaSinhVien = maSinhVien,
            MaDot = dot.Id,
            TenDoanhNghiep = request.TenDoanhNghiep.Trim(),
            MaSoThue = ChuanHoa(request.MaSoThue),
            DiaChi = ChuanHoa(request.DiaChi),
            LinhVuc = ChuanHoa(request.LinhVuc),
            ViTriThucTap = ChuanHoa(request.ViTriThucTap),
            NguoiHuongDan = ChuanHoa(request.NguoiHuongDan),
            ChucVuNguoiHuongDan = ChuanHoa(request.ChucVuNguoiHuongDan),
            EmailNguoiHuongDan = ChuanHoa(request.EmailNguoiHuongDan),
            SoDienThoaiNguoiHuongDan = ChuanHoa(request.SoDienThoaiNguoiHuongDan),
            LyDoChon = ChuanHoa(request.LyDoChon),
            TrangThaiDuyet = TrangThaiDuyetToTrinh.ChoDuyet
        };

        _db.ToTrinhDoanhNghiepNgoais.Add(toTrinh);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.ToTrinhDoanhNghiepNgoai, toTrinh.Id,
            moTa: $"Nộp tờ trình doanh nghiệp ngoài: {toTrinh.TenDoanhNghiep}",
            giaTriMoi: new { toTrinh.MaSinhVien, toTrinh.MaDot, toTrinh.TenDoanhNghiep, toTrinh.MaSoThue },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(toTrinh.Id, cancellationToken);
    }

    public async Task<ToTrinhDnNgoaiResponse> SuaAsync(
        string maToTrinh,
        SuaToTrinhDnNgoaiRequest request,
        CancellationToken cancellationToken = default)
    {
        var toTrinh = await _db.ToTrinhDoanhNghiepNgoais
            .Include(t => t.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(t => t.DotOjt)
            .Include(t => t.DoanhNghiep)
            .FirstOrDefaultAsync(t => t.Id == maToTrinh, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        await KiemTraLaSinhVienCuaToTrinhAsync(toTrinh, cancellationToken);

        if (toTrinh.TrangThaiDuyet != TrangThaiDuyetToTrinh.ChoDuyet)
            throw AppException.Conflict("Chỉ sửa được tờ trình đang chờ duyệt.");

        var truoc = new
        {
            toTrinh.TenDoanhNghiep,
            toTrinh.MaSoThue,
            toTrinh.DiaChi,
            toTrinh.ViTriThucTap
        };

        toTrinh.TenDoanhNghiep = request.TenDoanhNghiep.Trim();
        toTrinh.MaSoThue = ChuanHoa(request.MaSoThue);
        toTrinh.DiaChi = ChuanHoa(request.DiaChi);
        toTrinh.LinhVuc = ChuanHoa(request.LinhVuc);
        toTrinh.ViTriThucTap = ChuanHoa(request.ViTriThucTap);
        toTrinh.NguoiHuongDan = ChuanHoa(request.NguoiHuongDan);
        toTrinh.ChucVuNguoiHuongDan = ChuanHoa(request.ChucVuNguoiHuongDan);
        toTrinh.EmailNguoiHuongDan = ChuanHoa(request.EmailNguoiHuongDan);
        toTrinh.SoDienThoaiNguoiHuongDan = ChuanHoa(request.SoDienThoaiNguoiHuongDan);
        toTrinh.LyDoChon = ChuanHoa(request.LyDoChon);
        toTrinh.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.ToTrinhDoanhNghiepNgoai, toTrinh.Id,
            moTa: "Cập nhật tờ trình doanh nghiệp ngoài",
            giaTriCu: truoc,
            giaTriMoi: new { toTrinh.TenDoanhNghiep, toTrinh.MaSoThue, toTrinh.DiaChi, toTrinh.ViTriThucTap },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(toTrinh);
    }

    public async Task XoaAsync(string maToTrinh, CancellationToken cancellationToken = default)
    {
        var toTrinh = await _db.ToTrinhDoanhNghiepNgoais
            .FirstOrDefaultAsync(t => t.Id == maToTrinh, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        await KiemTraLaSinhVienCuaToTrinhAsync(toTrinh, cancellationToken);

        if (toTrinh.TrangThaiDuyet != TrangThaiDuyetToTrinh.ChoDuyet)
            throw AppException.Conflict("Chỉ xoá được tờ trình đang chờ duyệt.");

        toTrinh.DaXoa = true;
        toTrinh.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.ToTrinhDoanhNghiepNgoai, toTrinh.Id,
            moTa: "Xoá mềm tờ trình doanh nghiệp ngoài",
            giaTriCu: new { toTrinh.MaSinhVien, toTrinh.MaDot, toTrinh.TenDoanhNghiep },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Giáo vụ duyệt
    // -------------------------------------------------------------------
    public async Task<ToTrinhDnNgoaiResponse> DuyetAsync(
        string maToTrinh,
        DuyetToTrinhRequest request,
        CancellationToken cancellationToken = default)
    {
        // Giữ nguyên nhánh 404 cũ cho người không có quyền duyệt (HTTP trả 403 ở [Authorize]).
        if (!LaNguoiDuyetToTrinh)
            throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        var toTrinh = await _db.ToTrinhDoanhNghiepNgoais
            .Include(t => t.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(t => t.DotOjt)
            .Include(t => t.DoanhNghiep)
            .FirstOrDefaultAsync(t => t.Id == maToTrinh, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        if (toTrinh.TrangThaiDuyet != TrangThaiDuyetToTrinh.ChoDuyet)
            throw AppException.Conflict("Tờ trình đã được xử lý.");

        if (!request.Duyet && string.IsNullOrWhiteSpace(request.GhiChuKiemTra))
        {
            throw new AppException(
                "Phải ghi lý do khi từ chối tờ trình.",
                422,
                new Dictionary<string, string[]> { ["ghiChuKiemTra"] = new[] { "Lý do không được để trống." } });
        }

        var truoc = toTrinh.TrangThaiDuyet;

        if (request.Duyet)
        {
            var doanhNghiep = await GanHoacTaoDoanhNghiepAsync(toTrinh, request.MaDoanhNghiep, cancellationToken);

            toTrinh.MaDoanhNghiep = doanhNghiep.Id;
            toTrinh.TrangThaiDuyet = TrangThaiDuyetToTrinh.DaDuyet;
        }
        else
        {
            toTrinh.TrangThaiDuyet = TrangThaiDuyetToTrinh.TuChoi;
        }

        toTrinh.GhiChuKiemTra = ChuanHoa(request.GhiChuKiemTra);
        toTrinh.NguoiDuyet = _currentUser.MaNguoiDung;
        toTrinh.NgayDuyet = DateTime.UtcNow;
        toTrinh.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.ToTrinhDoanhNghiepNgoai, toTrinh.Id,
            moTa: request.Duyet ? "Duyệt tờ trình doanh nghiệp ngoài" : "Từ chối tờ trình doanh nghiệp ngoài",
            giaTriCu: new { TrangThaiDuyet = truoc },
            giaTriMoi: new { toTrinh.TrangThaiDuyet, toTrinh.MaDoanhNghiep, toTrinh.GhiChuKiemTra, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroDuyetToTrinh },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(toTrinh);
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------

    /// <summary>
    /// Duyệt tờ trình: gắn doanh nghiệp có sẵn (theo id hoặc MST) hoặc tạo mới doanh nghiệp
    /// ngoài liên kết từ thông tin sinh viên khai.
    /// </summary>
    private async Task<DoanhNghiep> GanHoacTaoDoanhNghiepAsync(
        ToTrinhDoanhNghiepNgoai toTrinh,
        string? maDoanhNghiep,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(maDoanhNghiep))
        {
            return await _db.DoanhNghieps
                       .FirstOrDefaultAsync(d => d.Id == maDoanhNghiep, cancellationToken)
                   ?? throw AppException.NotFound("Không tìm thấy doanh nghiệp cần gắn.");
        }

        var maSoThue = ChuanHoa(toTrinh.MaSoThue);

        if (string.IsNullOrWhiteSpace(maSoThue))
        {
            throw new AppException(
                "Phải nhập mã số thuế để tạo doanh nghiệp từ tờ trình.",
                422,
                new Dictionary<string, string[]> { ["maSoThue"] = new[] { "Mã số thuế không được để trống." } });
        }

        // doanh_nghiep.ma_so_thue là UNIQUE toàn phần → kiểm tra cả bản ghi đã xoá mềm
        var daTonTai = await _db.DoanhNghieps.IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.MaSoThue == maSoThue, cancellationToken);

        if (daTonTai is not null)
        {
            if (daTonTai.DaXoa)
                throw AppException.Conflict($"Doanh nghiệp có mã số thuế {maSoThue} đã bị xoá khỏi hệ thống.");

            return daTonTai;
        }

        var doanhNghiep = new DoanhNghiep
        {
            TenDoanhNghiep = toTrinh.TenDoanhNghiep,
            MaSoThue = maSoThue,
            LinhVuc = toTrinh.LinhVuc,
            EmailLienHe = toTrinh.EmailNguoiHuongDan,
            SoDienThoaiLienHe = toTrinh.SoDienThoaiNguoiHuongDan,
            DiaChiTruSo = toTrinh.DiaChi,
            DiaChiChiNhanhThucTap = toTrinh.DiaChi,
            LoaiDoanhNghiep = LoaiDoanhNghiep.NgoaiLienKet,
            TrangThai = TrangThaiDoanhNghiep.ChoPhepTaoTaiKhoan,
            GhiChu = "Tạo tự động khi duyệt tờ trình doanh nghiệp ngoài."
        };

        _db.DoanhNghieps.Add(doanhNghiep);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DoanhNghiep, doanhNghiep.Id,
            moTa: $"Tạo doanh nghiệp ngoài liên kết từ tờ trình: {doanhNghiep.TenDoanhNghiep}",
            giaTriMoi: new { doanhNghiep.TenDoanhNghiep, doanhNghiep.MaSoThue, doanhNghiep.LoaiDoanhNghiep, doanhNghiep.TrangThai, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroDuyetToTrinh },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return doanhNghiep;
    }

    private async Task<IQueryable<ToTrinhDoanhNghiepNgoai>> ApDungDataScopeAsync(
        IQueryable<ToTrinhDoanhNghiepNgoai> q,
        CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return q;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
            return maSv is null ? q.Where(_ => false) : q.Where(t => t.MaSinhVien == maSv);
        }

        return q.Where(_ => false);
    }

    private async Task KiemTraQuyenXemAsync(ToTrinhDoanhNghiepNgoai toTrinh, CancellationToken cancellationToken)
    {
        if (LaXemToanBo) return;

        if (_currentUser.IsInRole(VaiTro.SinhVien))
        {
            if (await LayMaSinhVienCuaToiAsync(cancellationToken) != toTrinh.MaSinhVien)
                throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");
            return;
        }

        throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");
    }

    private async Task KiemTraLaSinhVienCuaToTrinhAsync(
        ToTrinhDoanhNghiepNgoai toTrinh,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");

        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
        if (maSv is null || maSv != toTrinh.MaSinhVien)
            throw AppException.NotFound("Không tìm thấy tờ trình doanh nghiệp ngoài.");
    }

    private Task<string?> LayMaSinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(s => (string?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static string? ChuanHoa(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();

    private static ToTrinhDnNgoaiResponse Map(ToTrinhDoanhNghiepNgoai t) => new()
    {
        MaToTrinh = t.Id,
        MaSinhVien = t.MaSinhVien,
        MaSoSinhVien = t.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = t.SinhVien?.NguoiDung?.HoTen,
        MaDot = t.MaDot,
        TenDot = t.DotOjt?.TenDot,
        TenDoanhNghiep = t.TenDoanhNghiep,
        MaSoThue = t.MaSoThue,
        DiaChi = t.DiaChi,
        LinhVuc = t.LinhVuc,
        ViTriThucTap = t.ViTriThucTap,
        NguoiHuongDan = t.NguoiHuongDan,
        ChucVuNguoiHuongDan = t.ChucVuNguoiHuongDan,
        EmailNguoiHuongDan = t.EmailNguoiHuongDan,
        SoDienThoaiNguoiHuongDan = t.SoDienThoaiNguoiHuongDan,
        LyDoChon = t.LyDoChon,
        TrangThaiDuyet = t.TrangThaiDuyet,
        NguoiDuyet = t.NguoiDuyet,
        NgayDuyet = t.NgayDuyet,
        GhiChuKiemTra = t.GhiChuKiemTra,
        MaDoanhNghiep = t.MaDoanhNghiep,
        TenDoanhNghiepDaTao = t.DoanhNghiep?.TenDoanhNghiep,
        NgayTao = t.NgayTao
    };
}
