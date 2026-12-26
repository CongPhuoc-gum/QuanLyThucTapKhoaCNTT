using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Hồ sơ sinh viên (P3.7): chứng chỉ ngoại ngữ (giáo vụ xác minh), kỹ năng theo danh mục
/// và kinh nghiệm làm việc. Sinh viên chỉ ghi dữ liệu của mình; quản lý chỉ đọc và xác minh.
/// </summary>
public class HoSoSinhVienService : IHoSoSinhVienService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public HoSoSinhVienService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private bool LaQuanLy => VaiTro.LaQuanLyDaoTao(_currentUser.VaiTro);

    /// <summary>Trưởng bộ môn/Admin (kể cả kiêm nhiệm) — vai trò vận hành xác minh chứng chỉ, khớp giao diện.</summary>
    private bool LaVanHanh => _currentUser.CacVaiTro.Any(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private bool LaSinhVien => _currentUser.IsInRole(VaiTro.SinhVien);

    // ===================================================================
    // P3.7a — Chứng chỉ ngoại ngữ
    // ===================================================================
    public async Task<List<ChungChiResponse>> DanhSachChungChiAsync(
        ChungChiQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.ChungChiNgoaiNgus.AsNoTracking().AsQueryable();

        if (LaSinhVien)
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

            q = q.Where(c => c.MaSinhVien == maSv);
        }
        else if (!LaQuanLy)
        {
            q = q.Where(_ => false);
        }
        else if (!string.IsNullOrWhiteSpace(query.MaSinhVien))
        {
            q = q.Where(c => c.MaSinhVien == query.MaSinhVien);
        }

        if (!string.IsNullOrWhiteSpace(query.TrangThaiXacMinh))
            q = q.Where(c => c.TrangThaiXacMinh == query.TrangThaiXacMinh);

        return await q
            .OrderByDescending(c => c.NgayTao)
            .Select(c => new ChungChiResponse
            {
                MaChungChi = c.Id,
                MaSinhVien = c.MaSinhVien,
                MaSoSinhVien = c.SinhVien != null ? c.SinhVien.MaSoSinhVien : null,
                HoTenSinhVien = c.SinhVien != null ? c.SinhVien.NguoiDung.HoTen : null,
                TenChungChi = c.TenChungChi,
                NgonNgu = c.NgonNgu,
                SoDiem = c.SoDiem,
                CapDo = c.CapDo,
                NgayCap = c.NgayCap,
                NgayHetHan = c.NgayHetHan,
                NoiCap = c.NoiCap,
                UrlFileScan = c.UrlFileScan,
                CoFileScan = c.DuLieuFileScan != null && c.DuLieuFileScan.Length > 0,
                TenFileScan = c.TenFileScan,
                TrangThaiXacMinh = c.TrangThaiXacMinh,
                NguoiXacMinh = c.NguoiXacMinh,
                GhiChu = c.GhiChu,
                NgayTao = c.NgayTao
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ChungChiResponse> TaoChungChiAsync(
        TaoChungChiRequest request,
        CancellationToken cancellationToken = default)
    {
        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        var chungChi = new ChungChiNgoaiNgu
        {
            MaSinhVien = maSv,
            TenChungChi = request.TenChungChi.Trim(),
            NgonNgu = ChuanHoa(request.NgonNgu),
            SoDiem = request.SoDiem,
            CapDo = ChuanHoa(request.CapDo),
            NgayCap = request.NgayCap,
            NgayHetHan = request.NgayHetHan,
            NoiCap = ChuanHoa(request.NoiCap),
            UrlFileScan = ChuanHoa(request.UrlFileScan),
            TrangThaiXacMinh = TrangThaiXacMinhChungChi.ChoXacMinh
        };

        _db.ChungChiNgoaiNgus.Add(chungChi);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.ChungChiNgoaiNgu, chungChi.Id,
            moTa: $"Thêm chứng chỉ ngoại ngữ: {chungChi.TenChungChi}",
            giaTriMoi: new { chungChi.MaSinhVien, chungChi.TenChungChi, chungChi.SoDiem, chungChi.TrangThaiXacMinh },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietChungChiAsync(chungChi.Id, cancellationToken);
    }

    public async Task<ChungChiResponse> SuaChungChiAsync(
        string maChungChi,
        SuaChungChiRequest request,
        CancellationToken cancellationToken = default)
    {
        var chungChi = await _db.ChungChiNgoaiNgus
            .Include(c => c.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        await KiemTraLaSinhVienSoHuuAsync(chungChi.MaSinhVien, cancellationToken);

        if (chungChi.TrangThaiXacMinh == TrangThaiXacMinhChungChi.DaXacMinh)
            throw AppException.Conflict("Chứng chỉ đã được xác minh, không thể sửa.");

        var truoc = new { chungChi.TenChungChi, chungChi.SoDiem, chungChi.TrangThaiXacMinh };

        chungChi.TenChungChi = request.TenChungChi.Trim();
        chungChi.NgonNgu = ChuanHoa(request.NgonNgu);
        chungChi.SoDiem = request.SoDiem;
        chungChi.CapDo = ChuanHoa(request.CapDo);
        chungChi.NgayCap = request.NgayCap;
        chungChi.NgayHetHan = request.NgayHetHan;
        chungChi.NoiCap = ChuanHoa(request.NoiCap);
        chungChi.UrlFileScan = ChuanHoa(request.UrlFileScan);
        chungChi.NgaySua = DateTime.UtcNow;

        // Sửa lại thì phải chờ giáo vụ xác minh lại
        chungChi.TrangThaiXacMinh = TrangThaiXacMinhChungChi.ChoXacMinh;
        chungChi.NguoiXacMinh = null;
        chungChi.GhiChu = null;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.ChungChiNgoaiNgu, chungChi.Id,
            moTa: "Cập nhật chứng chỉ ngoại ngữ",
            giaTriCu: truoc,
            giaTriMoi: new { chungChi.TenChungChi, chungChi.SoDiem, chungChi.TrangThaiXacMinh },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietChungChiAsync(chungChi.Id, cancellationToken);
    }

    public async Task<ChungChiResponse> XacMinhChungChiAsync(
        string maChungChi,
        XacMinhChungChiRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!LaVanHanh)
            throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        var chungChi = await _db.ChungChiNgoaiNgus
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        if (chungChi.TrangThaiXacMinh != TrangThaiXacMinhChungChi.ChoXacMinh)
            throw AppException.Conflict("Chứng chỉ đã được xử lý xác minh.");

        if (!request.Duyet && string.IsNullOrWhiteSpace(request.GhiChu))
        {
            throw new AppException(
                "Phải ghi lý do khi từ chối chứng chỉ.",
                422,
                new Dictionary<string, string[]> { ["ghiChu"] = new[] { "Lý do không được để trống." } });
        }

        var truoc = chungChi.TrangThaiXacMinh;

        chungChi.TrangThaiXacMinh = request.Duyet
            ? TrangThaiXacMinhChungChi.DaXacMinh
            : TrangThaiXacMinhChungChi.TuChoi;
        chungChi.GhiChu = ChuanHoa(request.GhiChu);
        chungChi.NguoiXacMinh = _currentUser.MaNguoiDung;
        chungChi.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.ChungChiNgoaiNgu, chungChi.Id,
            moTa: request.Duyet ? "Xác minh chứng chỉ ngoại ngữ" : "Từ chối chứng chỉ ngoại ngữ",
            giaTriCu: new { TrangThaiXacMinh = truoc },
            giaTriMoi: new { chungChi.TrangThaiXacMinh, chungChi.GhiChu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietChungChiAsync(chungChi.Id, cancellationToken);
    }

    public async Task XoaChungChiAsync(string maChungChi, CancellationToken cancellationToken = default)
    {
        var chungChi = await _db.ChungChiNgoaiNgus
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        await KiemTraLaSinhVienSoHuuAsync(chungChi.MaSinhVien, cancellationToken);

        if (chungChi.TrangThaiXacMinh == TrangThaiXacMinhChungChi.DaXacMinh)
            throw AppException.Conflict("Chứng chỉ đã được xác minh, không thể xoá.");

        chungChi.DaXoa = true;
        chungChi.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.ChungChiNgoaiNgu, chungChi.Id,
            moTa: $"Xoá mềm chứng chỉ ngoại ngữ: {chungChi.TenChungChi}",
            giaTriCu: new { chungChi.MaSinhVien, chungChi.TenChungChi, chungChi.TrangThaiXacMinh },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // File scan đính kèm chứng chỉ (ảnh/PDF ≤4MB, bytea) — bằng chứng để xác minh
    // -------------------------------------------------------------------
    private const int KichThuocFileScanToiDa = 4 * 1024 * 1024;

    private static AppException Loi422FileScan(string noiDung)
        => new(noiDung, 422, new Dictionary<string, string[]> { ["file"] = new[] { noiDung } });

    private static void KiemTraFileScanHopLe(string tenFile, byte[] duLieu)
    {
        var duoi = Path.GetExtension(tenFile).ToLowerInvariant();
        if (duoi is not (".pdf" or ".png" or ".jpg" or ".jpeg"))
            throw Loi422FileScan("Chỉ chấp nhận file scan .pdf/.png/.jpg/.jpeg.");
        if (duLieu.Length == 0)
            throw Loi422FileScan("File tải lên đang trống.");
        if (duLieu.Length > KichThuocFileScanToiDa)
            throw Loi422FileScan("File scan tối đa 4 MB.");
        var hopLe = duoi switch
        {
            ".pdf" => duLieu.Length >= 5 && System.Text.Encoding.ASCII.GetString(duLieu, 0, 5) == "%PDF-",
            ".png" => duLieu.Length >= 8 && duLieu[0] == 0x89 && duLieu[1] == 0x50 && duLieu[2] == 0x4E && duLieu[3] == 0x47,
            _ => duLieu.Length >= 3 && duLieu[0] == 0xFF && duLieu[1] == 0xD8 && duLieu[2] == 0xFF
        };
        if (!hopLe)
            throw Loi422FileScan("Nội dung file không khớp với đuôi file (kiểm tra magic bytes).");
    }

    public async Task<ChungChiResponse> UploadFileChungChiAsync(string maChungChi, string tenFile, string? contentType, byte[] duLieu, CancellationToken cancellationToken = default)
    {
        var chungChi = await _db.ChungChiNgoaiNgus
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        await KiemTraLaSinhVienSoHuuAsync(chungChi.MaSinhVien, cancellationToken);

        if (chungChi.TrangThaiXacMinh == TrangThaiXacMinhChungChi.DaXacMinh)
            throw AppException.Conflict("Chứng chỉ đã được xác minh, không sửa được file scan.");

        var tenChuan = Path.GetFileName((tenFile ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(tenChuan) || tenChuan.Length > 150)
            throw Loi422FileScan("Tên file không hợp lệ.");
        KiemTraFileScanHopLe(tenChuan, duLieu);

        chungChi.TenFileScan = tenChuan;
        chungChi.ContentTypeFileScan = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim()[..Math.Min(100, contentType.Trim().Length)];
        chungChi.DuLieuFileScan = duLieu;
        chungChi.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.ChungChiNgoaiNgu, chungChi.Id,
            moTa: $"Tải lên file scan chứng chỉ {tenChuan}",
            giaTriMoi: new { chungChi.TenFileScan, KichThuoc = duLieu.LongLength },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietChungChiAsync(chungChi.Id, cancellationToken);
    }

    public async Task<FileChungChiResult> LayFileChungChiAsync(string maChungChi, CancellationToken cancellationToken = default)
    {
        var chungChi = await _db.ChungChiNgoaiNgus.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        var duocXem = false;
        if (LaSinhVien)
        {
            duocXem = await LayMaSinhVienCuaToiAsync(cancellationToken) == chungChi.MaSinhVien;
        }
        else if (LaQuanLy || VaiTro.DuocXemToanBo(_currentUser.CacVaiTro))
        {
            duocXem = true;
        }
        else if (_currentUser.IsInRole(VaiTro.GiangVien))
        {
            var maGv = await _db.GiangViens.AsNoTracking()
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => (string?)g.Id)
                .FirstOrDefaultAsync(cancellationToken);
            duocXem = maGv is not null && await _db.PhienOjts.AsNoTracking()
                .AnyAsync(p => p.MaSinhVien == chungChi.MaSinhVien && p.MaGiangVien == maGv, cancellationToken);
        }
        if (!duocXem)
            throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        if (chungChi.DuLieuFileScan is not { Length: > 0 })
            throw AppException.NotFound("Chứng chỉ chưa có file scan đính kèm.");

        return new FileChungChiResult
        {
            DuLieu = chungChi.DuLieuFileScan,
            TenFile = string.IsNullOrWhiteSpace(chungChi.TenFileScan) ? "chung-chi-scan" : chungChi.TenFileScan!,
            ContentType = string.IsNullOrWhiteSpace(chungChi.ContentTypeFileScan) ? "application/octet-stream" : chungChi.ContentTypeFileScan!
        };
    }

    // ===================================================================
    // P3.7b — Kỹ năng
    // ===================================================================
    public async Task<List<KyNangResponse>> DanhSachKyNangAsync(
        KyNangQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.KyNangs.AsNoTracking().AsQueryable();

        if (LaSinhVien)
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

            q = q.Where(k => k.MaSinhVien == maSv);
        }
        else if (!LaQuanLy)
        {
            q = q.Where(_ => false);
        }
        else if (!string.IsNullOrWhiteSpace(query.MaSinhVien))
        {
            q = q.Where(k => k.MaSinhVien == query.MaSinhVien);
        }

        return await q
            .OrderBy(k => k.DanhMucKyNang!.TenKyNang)
            .Select(k => new KyNangResponse
            {
                MaKyNang = k.Id,
                MaSinhVien = k.MaSinhVien,
                MaDanhMucKyNang = k.MaDanhMucKyNang,
                TenKyNang = k.DanhMucKyNang != null ? k.DanhMucKyNang.TenKyNang : null,
                NhomKyNang = k.DanhMucKyNang != null ? k.DanhMucKyNang.NhomKyNang : null,
                MucDo = k.MucDo,
                SoNamKinhNghiem = k.SoNamKinhNghiem,
                MoTa = k.MoTa,
                NgayTao = k.NgayTao
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<KyNangResponse> TaoKyNangAsync(
        TaoKyNangRequest request,
        CancellationToken cancellationToken = default)
    {
        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        var danhMuc = await _db.DanhMucKyNangs.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDanhMucKyNang, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy danh mục kỹ năng.");

        if (!danhMuc.DangHoatDong)
            throw AppException.Conflict("Danh mục kỹ năng đã ngừng sử dụng.");

        // UNIQUE (ma_sinh_vien, ma_danh_muc_ky_nang) là ràng buộc toàn phần:
        // nếu bản ghi cũ đã xoá mềm thì khôi phục lại thay vì báo trùng.
        var daCo = await _db.KyNangs.IgnoreQueryFilters()
            .FirstOrDefaultAsync(k => k.MaSinhVien == maSv && k.MaDanhMucKyNang == danhMuc.Id, cancellationToken);

        if (daCo is not null && !daCo.DaXoa)
            throw AppException.Conflict($"Bạn đã khai kỹ năng {danhMuc.TenKyNang}.");

        if (daCo is not null)
        {
            daCo.DaXoa = false;
            daCo.MucDo = request.MucDo;
            daCo.SoNamKinhNghiem = request.SoNamKinhNghiem;
            daCo.MoTa = ChuanHoa(request.MoTa);
            daCo.NgaySua = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            await _audit.GhiAsync(
                HanhDong.Them, TenBang.KyNang, daCo.Id,
                moTa: $"Khôi phục kỹ năng {danhMuc.TenKyNang}",
                giaTriMoi: new { daCo.MaSinhVien, daCo.MaDanhMucKyNang, daCo.MucDo },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            return await ChiTietKyNangAsync(daCo.Id, cancellationToken);
        }

        var kyNang = new KyNang
        {
            MaSinhVien = maSv,
            MaDanhMucKyNang = danhMuc.Id,
            MucDo = request.MucDo,
            SoNamKinhNghiem = request.SoNamKinhNghiem,
            MoTa = ChuanHoa(request.MoTa)
        };

        _db.KyNangs.Add(kyNang);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.KyNang, kyNang.Id,
            moTa: $"Thêm kỹ năng {danhMuc.TenKyNang}",
            giaTriMoi: new { kyNang.MaSinhVien, kyNang.MaDanhMucKyNang, kyNang.MucDo },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietKyNangAsync(kyNang.Id, cancellationToken);
    }

    public async Task<KyNangResponse> SuaKyNangAsync(
        string maKyNang,
        SuaKyNangRequest request,
        CancellationToken cancellationToken = default)
    {
        var kyNang = await _db.KyNangs
            .FirstOrDefaultAsync(k => k.Id == maKyNang, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kỹ năng.");

        await KiemTraLaSinhVienSoHuuAsync(kyNang.MaSinhVien, cancellationToken);

        var truoc = new { kyNang.MucDo, kyNang.SoNamKinhNghiem };

        kyNang.MucDo = request.MucDo;
        kyNang.SoNamKinhNghiem = request.SoNamKinhNghiem;
        kyNang.MoTa = ChuanHoa(request.MoTa);
        kyNang.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.KyNang, kyNang.Id,
            moTa: "Cập nhật kỹ năng",
            giaTriCu: truoc,
            giaTriMoi: new { kyNang.MucDo, kyNang.SoNamKinhNghiem },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietKyNangAsync(kyNang.Id, cancellationToken);
    }

    public async Task XoaKyNangAsync(string maKyNang, CancellationToken cancellationToken = default)
    {
        var kyNang = await _db.KyNangs
            .FirstOrDefaultAsync(k => k.Id == maKyNang, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kỹ năng.");

        await KiemTraLaSinhVienSoHuuAsync(kyNang.MaSinhVien, cancellationToken);

        kyNang.DaXoa = true;
        kyNang.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.KyNang, kyNang.Id,
            moTa: "Xoá mềm kỹ năng",
            giaTriCu: new { kyNang.MaSinhVien, kyNang.MaDanhMucKyNang, kyNang.MucDo },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // ===================================================================
    // P3.7c — Kinh nghiệm
    // ===================================================================
    public async Task<List<KinhNghiemResponse>> DanhSachKinhNghiemAsync(
        KinhNghiemQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.KinhNghiems.AsNoTracking().AsQueryable();

        if (LaSinhVien)
        {
            var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

            q = q.Where(k => k.MaSinhVien == maSv);
        }
        else if (!LaQuanLy)
        {
            q = q.Where(_ => false);
        }
        else if (!string.IsNullOrWhiteSpace(query.MaSinhVien))
        {
            q = q.Where(k => k.MaSinhVien == query.MaSinhVien);
        }

        return await q
            .OrderByDescending(k => k.TuNgay)
            .Select(k => new KinhNghiemResponse
            {
                MaKinhNghiem = k.Id,
                MaSinhVien = k.MaSinhVien,
                TenCongTy = k.TenCongTy,
                ViTriLamViec = k.ViTriLamViec,
                LinhVuc = k.LinhVuc,
                TuNgay = k.TuNgay,
                DenNgay = k.DenNgay,
                MoTaCongViec = k.MoTaCongViec,
                NgayTao = k.NgayTao
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<KinhNghiemResponse> TaoKinhNghiemAsync(
        TaoKinhNghiemRequest request,
        CancellationToken cancellationToken = default)
    {
        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        var kinhNghiem = new KinhNghiem
        {
            MaSinhVien = maSv,
            TenCongTy = ChuanHoa(request.TenCongTy),
            ViTriLamViec = ChuanHoa(request.ViTriLamViec),
            LinhVuc = ChuanHoa(request.LinhVuc),
            TuNgay = request.TuNgay,
            DenNgay = request.DenNgay,
            MoTaCongViec = ChuanHoa(request.MoTaCongViec)
        };

        _db.KinhNghiems.Add(kinhNghiem);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.KinhNghiem, kinhNghiem.Id,
            moTa: $"Thêm kinh nghiệm tại {kinhNghiem.TenCongTy}",
            giaTriMoi: new { kinhNghiem.MaSinhVien, kinhNghiem.TenCongTy, kinhNghiem.ViTriLamViec },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietKinhNghiemAsync(kinhNghiem.Id, cancellationToken);
    }

    public async Task<KinhNghiemResponse> SuaKinhNghiemAsync(
        string maKinhNghiem,
        SuaKinhNghiemRequest request,
        CancellationToken cancellationToken = default)
    {
        var kinhNghiem = await _db.KinhNghiems
            .FirstOrDefaultAsync(k => k.Id == maKinhNghiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kinh nghiệm làm việc.");

        await KiemTraLaSinhVienSoHuuAsync(kinhNghiem.MaSinhVien, cancellationToken);

        var truoc = new { kinhNghiem.TenCongTy, kinhNghiem.ViTriLamViec, kinhNghiem.TuNgay, kinhNghiem.DenNgay };

        kinhNghiem.TenCongTy = ChuanHoa(request.TenCongTy);
        kinhNghiem.ViTriLamViec = ChuanHoa(request.ViTriLamViec);
        kinhNghiem.LinhVuc = ChuanHoa(request.LinhVuc);
        kinhNghiem.TuNgay = request.TuNgay;
        kinhNghiem.DenNgay = request.DenNgay;
        kinhNghiem.MoTaCongViec = ChuanHoa(request.MoTaCongViec);
        kinhNghiem.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.KinhNghiem, kinhNghiem.Id,
            moTa: "Cập nhật kinh nghiệm làm việc",
            giaTriCu: truoc,
            giaTriMoi: new { kinhNghiem.TenCongTy, kinhNghiem.ViTriLamViec, kinhNghiem.TuNgay, kinhNghiem.DenNgay },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietKinhNghiemAsync(kinhNghiem.Id, cancellationToken);
    }

    public async Task XoaKinhNghiemAsync(string maKinhNghiem, CancellationToken cancellationToken = default)
    {
        var kinhNghiem = await _db.KinhNghiems
            .FirstOrDefaultAsync(k => k.Id == maKinhNghiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kinh nghiệm làm việc.");

        await KiemTraLaSinhVienSoHuuAsync(kinhNghiem.MaSinhVien, cancellationToken);

        kinhNghiem.DaXoa = true;
        kinhNghiem.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.KinhNghiem, kinhNghiem.Id,
            moTa: "Xoá mềm kinh nghiệm làm việc",
            giaTriCu: new { kinhNghiem.MaSinhVien, kinhNghiem.TenCongTy, kinhNghiem.ViTriLamViec },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // -------------------------------------------------------------------
    // Hỗ trợ nội bộ
    // -------------------------------------------------------------------

    private async Task<ChungChiResponse> ChiTietChungChiAsync(string maChungChi, CancellationToken cancellationToken)
    {
        var chungChi = await _db.ChungChiNgoaiNgus.AsNoTracking()
            .Include(c => c.SinhVien).ThenInclude(s => s!.NguoiDung)
            .FirstOrDefaultAsync(c => c.Id == maChungChi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy chứng chỉ ngoại ngữ.");

        return new ChungChiResponse
        {
            MaChungChi = chungChi.Id,
            MaSinhVien = chungChi.MaSinhVien,
            MaSoSinhVien = chungChi.SinhVien?.MaSoSinhVien,
            HoTenSinhVien = chungChi.SinhVien?.NguoiDung?.HoTen,
            TenChungChi = chungChi.TenChungChi,
            NgonNgu = chungChi.NgonNgu,
            SoDiem = chungChi.SoDiem,
            CapDo = chungChi.CapDo,
            NgayCap = chungChi.NgayCap,
            NgayHetHan = chungChi.NgayHetHan,
            NoiCap = chungChi.NoiCap,
            UrlFileScan = chungChi.UrlFileScan,
            CoFileScan = chungChi.DuLieuFileScan is { Length: > 0 },
            TenFileScan = chungChi.TenFileScan,
            TrangThaiXacMinh = chungChi.TrangThaiXacMinh,
            NguoiXacMinh = chungChi.NguoiXacMinh,
            GhiChu = chungChi.GhiChu,
            NgayTao = chungChi.NgayTao
        };
    }

    private async Task<KyNangResponse> ChiTietKyNangAsync(string maKyNang, CancellationToken cancellationToken)
    {
        var kyNang = await _db.KyNangs.AsNoTracking()
            .Include(k => k.DanhMucKyNang)
            .FirstOrDefaultAsync(k => k.Id == maKyNang, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kỹ năng.");

        return new KyNangResponse
        {
            MaKyNang = kyNang.Id,
            MaSinhVien = kyNang.MaSinhVien,
            MaDanhMucKyNang = kyNang.MaDanhMucKyNang,
            TenKyNang = kyNang.DanhMucKyNang?.TenKyNang,
            NhomKyNang = kyNang.DanhMucKyNang?.NhomKyNang,
            MucDo = kyNang.MucDo,
            SoNamKinhNghiem = kyNang.SoNamKinhNghiem,
            MoTa = kyNang.MoTa,
            NgayTao = kyNang.NgayTao
        };
    }

    private async Task<KinhNghiemResponse> ChiTietKinhNghiemAsync(string maKinhNghiem, CancellationToken cancellationToken)
    {
        var kinhNghiem = await _db.KinhNghiems.AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == maKinhNghiem, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy kinh nghiệm làm việc.");

        return new KinhNghiemResponse
        {
            MaKinhNghiem = kinhNghiem.Id,
            MaSinhVien = kinhNghiem.MaSinhVien,
            TenCongTy = kinhNghiem.TenCongTy,
            ViTriLamViec = kinhNghiem.ViTriLamViec,
            LinhVuc = kinhNghiem.LinhVuc,
            TuNgay = kinhNghiem.TuNgay,
            DenNgay = kinhNghiem.DenNgay,
            MoTaCongViec = kinhNghiem.MoTaCongViec,
            NgayTao = kinhNghiem.NgayTao
        };
    }

    // ===================================================================
    // P3.7d — Thông tin cơ bản (ngành đào tạo)
    // ===================================================================
    public async Task<ThongTinSinhVienResponse> ThongTinSinhVienAsync(CancellationToken cancellationToken = default)
    {
        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");
        return await LayThongTinAsync(maSv, cancellationToken);
    }

    public async Task<ThongTinSinhVienResponse> CapNhatNganhAsync(CapNhatNganhRequest request, CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên mới cập nhật được ngành của mình.");

        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        var sinhVien = await _db.SinhViens.Include(s => s.Nganh)
            .FirstOrDefaultAsync(s => s.Id == maSv, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        string? tenNganhMoi = null;
        if (!string.IsNullOrWhiteSpace(request.MaNganh))
        {
            var nganh = await _db.Nganhs.AsNoTracking()
                .FirstOrDefaultAsync(n => n.Id == request.MaNganh, cancellationToken)
                ?? throw new AppException(
                    "Ngành không hợp lệ.",
                    422,
                    new Dictionary<string, string[]> { ["maNganh"] = new[] { "Không tìm thấy ngành trong danh mục của trường." } });
            tenNganhMoi = nganh.TenNganh;
        }

        var giaTriCu = new { sinhVien.MaNganh, sinhVien.NganhHoc };
        sinhVien.MaNganh = string.IsNullOrWhiteSpace(request.MaNganh) ? null : request.MaNganh;
        // Đồng bộ cột text cũ để các màn hình cũ vẫn hiển thị đúng ngành.
        sinhVien.NganhHoc = tenNganhMoi ?? sinhVien.NganhHoc;
        sinhVien.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.SinhVien, sinhVien.Id,
            moTa: "Sinh viên cập nhật ngành đào tạo",
            giaTriCu,
            new { sinhVien.MaNganh, sinhVien.NganhHoc },
            _currentUser.MaNguoiDung,
            _currentUser.IpAddress,
            cancellationToken);

        return await LayThongTinAsync(maSv, cancellationToken);
    }

    private async Task<ThongTinSinhVienResponse> LayThongTinAsync(string maSv, CancellationToken cancellationToken)
    {
        var sv = await _db.SinhViens.AsNoTracking()
            .Include(s => s.NguoiDung)
            .Include(s => s.Nganh)
            .FirstOrDefaultAsync(s => s.Id == maSv, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

        return new ThongTinSinhVienResponse
        {
            MaSinhVien = sv.Id,
            MaSoSinhVien = sv.MaSoSinhVien,
            HoTen = sv.NguoiDung?.HoTen,
            Lop = sv.Lop,
            Khoa = sv.Khoa,
            NganhHoc = sv.NganhHoc,
            MaNganh = sv.MaNganh,
            TenNganh = sv.Nganh?.TenNganh ?? sv.NganhHoc,
            HeDaoTao = sv.HeDaoTao
        };
    }

    /// <summary>Sinh viên chỉ được thao tác trên dữ liệu của chính mình; truy cập chéo trả 404.</summary>
    private async Task KiemTraLaSinhVienSoHuuAsync(string maSinhVien, CancellationToken cancellationToken)
    {
        if (!LaSinhVien)
            throw AppException.NotFound("Không tìm thấy dữ liệu.");

        var maSv = await LayMaSinhVienCuaToiAsync(cancellationToken);
        if (maSv is null || maSv != maSinhVien)
            throw AppException.NotFound("Không tìm thấy dữ liệu.");
    }

    private Task<string?> LayMaSinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .Where(s => s.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(s => (string?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static string? ChuanHoa(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();
}
