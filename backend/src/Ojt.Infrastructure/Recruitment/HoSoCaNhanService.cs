using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship.Dtos;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Application.Storage;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>
/// Hồ sơ cá nhân (CV): sinh viên tạo nhiều hồ sơ, chọn 1 hồ sơ khi ứng tuyển.
/// Kỹ năng/kinh nghiệm/chứng chỉ lưu dạng mảng mã (JSON) để giữ đúng lựa chọn của từng CV.
/// </summary>
public class HoSoCaNhanService : IHoSoCaNhanService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IFileStorage? _storage;

    public HoSoCaNhanService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IFileStorage? storage = null)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _storage = storage;
    }

    private bool LaQuanLy => _currentUser.IsInRole(VaiTro.Admin) || _currentUser.IsInRole(VaiTro.GiaoVu);

    private bool LaGiangVien => _currentUser.IsInRole(VaiTro.GiangVien);

    private bool LaSinhVien => _currentUser.IsInRole(VaiTro.SinhVien);

    private bool LaDoanhNghiep => _currentUser.IsInRole(VaiTro.NhanVienDN);

    private Task<SinhVien?> LaySinhVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.SinhViens.AsNoTracking()
            .FirstOrDefaultAsync(s => s.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

    public async Task<List<HoSoCaNhanResponse>> DanhSachAsync(HoSoCaNhanQuery query, CancellationToken cancellationToken = default)
    {
        string? maSinhVien;

        if (LaSinhVien)
        {
            var sv = await LaySinhVienCuaToiAsync(cancellationToken);
            if (sv is null) return new List<HoSoCaNhanResponse>();
            maSinhVien = sv.Id;
        }
        else if (LaQuanLy || LaGiangVien)
        {
            maSinhVien = query.MaSinhVien;
            if (string.IsNullOrWhiteSpace(maSinhVien)) return new List<HoSoCaNhanResponse>();
        }
        else
        {
            throw AppException.Forbidden("Bạn không có quyền xem hồ sơ cá nhân của sinh viên.");
        }

        // Không kéo cột bytea du_lieu_file_cv khi liệt kê để danh sách nhẹ;
        // file PDF chỉ tải qua endpoint riêng.
        var items = await _db.HoSoCaNhans.AsNoTracking()
            .Where(h => h.MaSinhVien == maSinhVien)
            .OrderByDescending(h => h.NgayTao)
            .Select(h => new HoSoCaNhan
            {
                Id = h.Id,
                MaSinhVien = h.MaSinhVien,
                TieuDe = h.TieuDe,
                ViTriMongMuon = h.ViTriMongMuon,
                ThuGioiThieu = h.ThuGioiThieu,
                UrlFileCv = h.UrlFileCv,
                UrlHoSoNangLucSo = h.UrlHoSoNangLucSo,
                TenFileCv = h.TenFileCv,
                LoaiFileCv = h.LoaiFileCv,
                KichThuocFileCv = h.KichThuocFileCv,
                KyNangJson = h.KyNangJson,
                KinhNghiemJson = h.KinhNghiemJson,
                ChungChiJson = h.ChungChiJson,
                NgayTao = h.NgayTao,
                NgaySua = h.NgaySua
            })
            .ToListAsync(cancellationToken);

        var ketQua = new List<HoSoCaNhanResponse>(items.Count);
        foreach (var item in items)
            ketQua.Add(await MapAsync(item, cancellationToken));

        return ketQua;
    }

    public async Task<HoSoCaNhanResponse> ChiTietAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default)
    {
        // Không kéo cột bytea du_lieu_file_cv; file PDF tải qua endpoint riêng.
        var hoSo = await _db.HoSoCaNhans.AsNoTracking()
            .Where(h => h.Id == maHoSoCaNhan)
            .Select(h => new HoSoCaNhan
            {
                Id = h.Id,
                MaSinhVien = h.MaSinhVien,
                TieuDe = h.TieuDe,
                ViTriMongMuon = h.ViTriMongMuon,
                ThuGioiThieu = h.ThuGioiThieu,
                UrlFileCv = h.UrlFileCv,
                UrlHoSoNangLucSo = h.UrlHoSoNangLucSo,
                TenFileCv = h.TenFileCv,
                LoaiFileCv = h.LoaiFileCv,
                KichThuocFileCv = h.KichThuocFileCv,
                KyNangJson = h.KyNangJson,
                KinhNghiemJson = h.KinhNghiemJson,
                ChungChiJson = h.ChungChiJson,
                NgayTao = h.NgayTao,
                NgaySua = h.NgaySua
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        await KiemTraQuyenXemAsync(hoSo, cancellationToken);

        return await MapAsync(hoSo, cancellationToken);
    }

    public async Task<HoSoCaNhanResponse> TaoAsync(LuuHoSoCaNhanRequest request, CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên được tạo hồ sơ cá nhân.");

        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        await KiemTraMaThamChieuAsync(sv.Id, request, cancellationToken);

        var hoSo = new HoSoCaNhan
        {
            MaSinhVien = sv.Id,
            TieuDe = request.TieuDe.Trim(),
            ViTriMongMuon = Chuoi(request.ViTriMongMuon),
            ThuGioiThieu = Chuoi(request.ThuGioiThieu),
            UrlFileCv = Chuoi(request.UrlFileCv),
            UrlHoSoNangLucSo = KiemTraUrlHoSoNangLucSo(request.UrlHoSoNangLucSo),
            KyNangJson = JsonSerializer.Serialize(request.MaKyNangs.Distinct()),
            KinhNghiemJson = JsonSerializer.Serialize(request.MaKinhNghiems.Distinct()),
            ChungChiJson = JsonSerializer.Serialize(request.MaChungChis.Distinct())
        };

        _db.HoSoCaNhans.Add(hoSo);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.HoSoCaNhan, hoSo.Id,
            moTa: $"Tạo hồ sơ cá nhân “{hoSo.TieuDe}”",
            giaTriMoi: new { hoSo.TieuDe, hoSo.ViTriMongMuon },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await MapAsync(hoSo, cancellationToken);
    }

    public async Task<HoSoCaNhanResponse> SuaAsync(string maHoSoCaNhan, LuuHoSoCaNhanRequest request, CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên được sửa hồ sơ cá nhân.");

        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        var hoSo = await _db.HoSoCaNhans
            .FirstOrDefaultAsync(h => h.Id == maHoSoCaNhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        if (hoSo.MaSinhVien != sv.Id)
            throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        await KiemTraMaThamChieuAsync(sv.Id, request, cancellationToken);

        var truoc = new { hoSo.TieuDe, hoSo.ViTriMongMuon };

        hoSo.TieuDe = request.TieuDe.Trim();
        hoSo.ViTriMongMuon = Chuoi(request.ViTriMongMuon);
        hoSo.ThuGioiThieu = Chuoi(request.ThuGioiThieu);
        // null = giữ link cũ (dữ liệu cũ); chuỗi rỗng = bỏ link.
        if (request.UrlFileCv is not null)
            hoSo.UrlFileCv = Chuoi(request.UrlFileCv);
        if (request.UrlHoSoNangLucSo is not null)
            hoSo.UrlHoSoNangLucSo = KiemTraUrlHoSoNangLucSo(request.UrlHoSoNangLucSo);
        hoSo.KyNangJson = JsonSerializer.Serialize(request.MaKyNangs.Distinct());
        hoSo.KinhNghiemJson = JsonSerializer.Serialize(request.MaKinhNghiems.Distinct());
        hoSo.ChungChiJson = JsonSerializer.Serialize(request.MaChungChis.Distinct());
        hoSo.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoCaNhan, hoSo.Id,
            moTa: $"Sửa hồ sơ cá nhân “{hoSo.TieuDe}”",
            giaTriCu: truoc,
            giaTriMoi: new { hoSo.TieuDe, hoSo.ViTriMongMuon },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await MapAsync(hoSo, cancellationToken);
    }

    public async Task XoaAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên được xóa hồ sơ cá nhân.");

        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        var hoSo = await _db.HoSoCaNhans
            .FirstOrDefaultAsync(h => h.Id == maHoSoCaNhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        if (hoSo.MaSinhVien != sv.Id)
            throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        var dangDung = await _db.HoSoUngTuyens.AsNoTracking()
            .AnyAsync(h => h.MaHoSoCaNhan == hoSo.Id, cancellationToken);

        if (dangDung)
            throw AppException.Conflict("Hồ sơ đã được dùng để ứng tuyển, không thể xóa.");

        hoSo.DaXoa = true;
        hoSo.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.HoSoCaNhan, hoSo.Id,
            moTa: $"Xóa hồ sơ cá nhân “{hoSo.TieuDe}”",
            giaTriCu: new { hoSo.TieuDe },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    // Vercel giới hạn body request 4,5 MB nên chặn ở 4 MB để file đi qua được
    // toàn bộ đường truyền (multipart còn thêm phần header/boundary).
    private const int KichThuocFileCvToiDa = 4 * 1024 * 1024;

    /// <summary>Magic bytes của PDF: "%PDF-".</summary>
    private static readonly byte[] PdfMagic = { 0x25, 0x50, 0x44, 0x46, 0x2D };

    public async Task<HoSoCaNhanResponse> TaiFileCvAsync(
        string maHoSoCaNhan,
        string tenFile,
        string? loaiFile,
        byte[] duLieu,
        CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên được tải file CV cho hồ sơ của mình.");

        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        var hoSo = await _db.HoSoCaNhans
            .FirstOrDefaultAsync(h => h.Id == maHoSoCaNhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        if (hoSo.MaSinhVien != sv.Id)
            throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        var ten = Path.GetFileName((tenFile ?? string.Empty).Trim());
        if (string.IsNullOrWhiteSpace(ten))
            ten = "cv.pdf";

        var loi = new Dictionary<string, string[]>();
        if (!ten.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            loi["file"] = new[] { "Chỉ chấp nhận file PDF (.pdf)." };
        else if (duLieu.Length == 0)
            loi["file"] = new[] { "File CV rỗng." };
        else if (duLieu.Length > KichThuocFileCvToiDa)
            loi["file"] = new[] { "File CV tối đa 4 MB." };
        else if (duLieu.Length < PdfMagic.Length || !duLieu.AsSpan(0, PdfMagic.Length).SequenceEqual(PdfMagic))
            loi["file"] = new[] { "Nội dung file không phải PDF hợp lệ." };

        if (loi.Count > 0)
            throw new AppException("File CV không hợp lệ.", 422, loi);

        var truoc = new { hoSo.TenFileCv, hoSo.KichThuocFileCv };

        hoSo.TenFileCv = ten;
        hoSo.LoaiFileCv = string.IsNullOrWhiteSpace(loaiFile) ? "application/pdf" : loaiFile.Trim();
        hoSo.KichThuocFileCv = duLieu.Length;
        if (_storage is { DungObjectStorage: true })
        {
            hoSo.FileKey = await _storage.LuuAsync("cv", hoSo.Id, ten, duLieu, hoSo.LoaiFileCv, cancellationToken);
            hoSo.DuLieuFileCv = null;
        }
        else
        {
            hoSo.FileKey = null;
            hoSo.DuLieuFileCv = duLieu;
        }
        hoSo.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoCaNhan, hoSo.Id,
            moTa: $"Tải file CV PDF “{ten}”",
            giaTriCu: truoc,
            giaTriMoi: new { hoSo.TenFileCv, hoSo.KichThuocFileCv },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await MapAsync(hoSo, cancellationToken);
    }

    public async Task<FileCvResult> LayFileCvAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default)
    {
        var hoSo = await _db.HoSoCaNhans.AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == maHoSoCaNhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        await KiemTraQuyenXemAsync(hoSo, cancellationToken);

        byte[] duLieu;
        if (!string.IsNullOrWhiteSpace(hoSo.FileKey))
        {
            var tuKho = _storage is { DungObjectStorage: true } ? await _storage.DocAsync(hoSo.FileKey, cancellationToken) : null;
            duLieu = tuKho ?? throw AppException.NotFound("Không đọc được file CV từ kho lưu trữ.");
        }
        else if (hoSo.DuLieuFileCv is { Length: > 0 })
        {
            duLieu = hoSo.DuLieuFileCv;
        }
        else
        {
            throw AppException.NotFound("Hồ sơ chưa có file CV đính kèm.");
        }

        return new FileCvResult
        {
            DuLieu = duLieu,
            TenFile = string.IsNullOrWhiteSpace(hoSo.TenFileCv) ? "cv.pdf" : hoSo.TenFileCv,
            LoaiFile = string.IsNullOrWhiteSpace(hoSo.LoaiFileCv) ? "application/pdf" : hoSo.LoaiFileCv
        };
    }

    public async Task XoaFileCvAsync(string maHoSoCaNhan, CancellationToken cancellationToken = default)
    {
        if (!LaSinhVien)
            throw AppException.Forbidden("Chỉ sinh viên được xóa file CV của hồ sơ mình.");

        var sv = await LaySinhVienCuaToiAsync(cancellationToken)
            ?? throw AppException.Forbidden("Tài khoản chưa có hồ sơ sinh viên.");

        var hoSo = await _db.HoSoCaNhans
            .FirstOrDefaultAsync(h => h.Id == maHoSoCaNhan, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        if (hoSo.MaSinhVien != sv.Id)
            throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");

        if (hoSo.DuLieuFileCv is null && string.IsNullOrWhiteSpace(hoSo.FileKey))
            throw AppException.NotFound("Hồ sơ chưa có file CV đính kèm.");

        var truoc = new { hoSo.TenFileCv, hoSo.KichThuocFileCv };

        hoSo.TenFileCv = null;
        hoSo.LoaiFileCv = null;
        hoSo.KichThuocFileCv = null;
        hoSo.DuLieuFileCv = null;
        hoSo.FileKey = null;
        hoSo.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.HoSoCaNhan, hoSo.Id,
            moTa: "Xóa file CV đính kèm",
            giaTriCu: truoc,
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task<List<SinhVienChonResponse>> TimSinhVienAsync(string? tuKhoa, CancellationToken cancellationToken = default)
    {
        if (!LaQuanLy && !LaGiangVien)
            throw AppException.Forbidden("Chỉ giảng viên, giáo vụ hoặc admin được tìm sinh viên.");

        var q = _db.SinhViens.AsNoTracking().Include(s => s.NguoiDung).AsQueryable();

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim().ToLower();
            q = q.Where(s => s.MaSoSinhVien.ToLower().Contains(tk)
                             || s.NguoiDung.HoTen.ToLower().Contains(tk)
                             || s.NguoiDung.Email.ToLower().Contains(tk));
        }

        return await q
            .OrderBy(s => s.MaSoSinhVien)
            .Take(50)
            .Select(s => new SinhVienChonResponse
            {
                MaSinhVien = s.Id,
                MaSoSinhVien = s.MaSoSinhVien,
                HoTen = s.NguoiDung.HoTen,
                Email = s.NguoiDung.Email,
                Lop = s.Lop,
                NganhHoc = s.NganhHoc,
                SoHoSoCaNhan = _db.HoSoCaNhans.Count(h => h.MaSinhVien == s.Id)
            })
            .ToListAsync(cancellationToken);
    }

    // -------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------

    private static string? Chuoi(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Link hồ sơ năng lực số: trống = null; có giá trị phải là URL http/https tuyệt đối (422).</summary>
    private static string? KiemTraUrlHoSoNangLucSo(string? raw)
    {
        var giaTri = Chuoi(raw);
        if (giaTri is null) return null;

        if (!Uri.TryCreate(giaTri, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new AppException(
                "Link hồ sơ năng lực số phải là đường dẫn http:// hoặc https:// hợp lệ.",
                422,
                new Dictionary<string, string[]> { ["urlHoSoNangLucSo"] = new[] { "Đường dẫn phải bắt đầu bằng http:// hoặc https://" } });
        }

        return giaTri;
    }

    /// <summary>Mã kỹ năng/kinh nghiệm/chứng chỉ phải thuộc đúng sinh viên.</summary>
    private async Task KiemTraMaThamChieuAsync(string maSinhVien, LuuHoSoCaNhanRequest request, CancellationToken cancellationToken)
    {
        var loi = new Dictionary<string, string[]>();

        if (request.MaKyNangs.Count > 0)
        {
            var hopLe = await _db.KyNangs.AsNoTracking()
                .CountAsync(k => k.MaSinhVien == maSinhVien && request.MaKyNangs.Contains(k.Id), cancellationToken);
            if (hopLe != request.MaKyNangs.Distinct().Count())
                loi["maKyNangs"] = new[] { "Có kỹ năng không thuộc hồ sơ của bạn." };
        }

        if (request.MaKinhNghiems.Count > 0)
        {
            var hopLe = await _db.KinhNghiems.AsNoTracking()
                .CountAsync(k => k.MaSinhVien == maSinhVien && request.MaKinhNghiems.Contains(k.Id), cancellationToken);
            if (hopLe != request.MaKinhNghiems.Distinct().Count())
                loi["maKinhNghiems"] = new[] { "Có kinh nghiệm không thuộc hồ sơ của bạn." };
        }

        if (request.MaChungChis.Count > 0)
        {
            var hopLe = await _db.ChungChiNgoaiNgus.AsNoTracking()
                .CountAsync(c => c.MaSinhVien == maSinhVien && request.MaChungChis.Contains(c.Id), cancellationToken);
            if (hopLe != request.MaChungChis.Distinct().Count())
                loi["maChungChis"] = new[] { "Có chứng chỉ không thuộc hồ sơ của bạn." };
        }

        if (loi.Count > 0)
            throw new AppException("Dữ liệu hồ sơ không hợp lệ.", 422, loi);
    }

    private async Task KiemTraQuyenXemAsync(HoSoCaNhan hoSo, CancellationToken cancellationToken)
    {
        if (LaQuanLy || LaGiangVien) return;

        if (LaSinhVien)
        {
            var sv = await LaySinhVienCuaToiAsync(cancellationToken);
            if (sv is not null && sv.Id == hoSo.MaSinhVien) return;
            throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");
        }

        if (LaDoanhNghiep)
        {
            var nhanVien = await _db.NhanVienDns.AsNoTracking()
                .FirstOrDefaultAsync(x => x.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);

            if (nhanVien is not null)
            {
                var q = _db.HoSoUngTuyens.AsNoTracking()
                    .Where(h => h.MaHoSoCaNhan == hoSo.Id
                                && h.BaiTuyenDung != null
                                && h.BaiTuyenDung.MaDoanhNghiep == nhanVien.MaDoanhNghiep);

                // Mentor chỉ xem CV của hồ sơ mình được gán.
                if (!VaiTroNoiBo.LaHr(nhanVien.VaiTroNoiBo))
                    q = q.Where(h => h.MaMentor == nhanVien.Id);

                if (await q.AnyAsync(cancellationToken)) return;
            }
        }

        throw AppException.NotFound("Không tìm thấy hồ sơ cá nhân.");
    }

    private async Task<HoSoCaNhanResponse> MapAsync(HoSoCaNhan hoSo, CancellationToken cancellationToken)
    {
        var sv = await _db.SinhViens.AsNoTracking()
            .Include(s => s.NguoiDung)
            .FirstOrDefaultAsync(s => s.Id == hoSo.MaSinhVien, cancellationToken);

        var maKyNangs = DocMang(hoSo.KyNangJson);
        var maKinhNghiems = DocMang(hoSo.KinhNghiemJson);
        var maChungChis = DocMang(hoSo.ChungChiJson);

        var kyNangs = maKyNangs.Count == 0
            ? new List<KyNangResponse>()
            : await _db.KyNangs.AsNoTracking()
                .Include(k => k.DanhMucKyNang)
                .Where(k => k.MaSinhVien == hoSo.MaSinhVien && maKyNangs.Contains(k.Id))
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

        var kinhNghiems = maKinhNghiems.Count == 0
            ? new List<KinhNghiemResponse>()
            : await _db.KinhNghiems.AsNoTracking()
                .Where(k => k.MaSinhVien == hoSo.MaSinhVien && maKinhNghiems.Contains(k.Id))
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

        var chungChis = maChungChis.Count == 0
            ? new List<ChungChiResponse>()
            : await _db.ChungChiNgoaiNgus.AsNoTracking()
                .Where(c => c.MaSinhVien == hoSo.MaSinhVien && maChungChis.Contains(c.Id))
                .OrderBy(c => c.TenChungChi)
                .Select(c => new ChungChiResponse
                {
                    MaChungChi = c.Id,
                    MaSinhVien = c.MaSinhVien,
                    TenChungChi = c.TenChungChi,
                    NgonNgu = c.NgonNgu,
                    SoDiem = c.SoDiem,
                    CapDo = c.CapDo,
                    NgayCap = c.NgayCap,
                    NgayHetHan = c.NgayHetHan,
                    NoiCap = c.NoiCap,
                    UrlFileScan = c.UrlFileScan,
                    TrangThaiXacMinh = c.TrangThaiXacMinh,
                    NguoiXacMinh = c.NguoiXacMinh,
                    GhiChu = c.GhiChu,
                    NgayTao = c.NgayTao
                })
                .ToListAsync(cancellationToken);

        return new HoSoCaNhanResponse
        {
            MaHoSoCaNhan = hoSo.Id,
            MaSinhVien = hoSo.MaSinhVien,
            MaSoSinhVien = sv?.MaSoSinhVien,
            HoTenSinhVien = sv?.NguoiDung.HoTen,
            Lop = sv?.Lop,
            NganhHoc = sv?.NganhHoc,
            EmailSinhVien = sv?.NguoiDung.Email,
            TieuDe = hoSo.TieuDe,
            ViTriMongMuon = hoSo.ViTriMongMuon,
            ThuGioiThieu = hoSo.ThuGioiThieu,
            UrlFileCv = hoSo.UrlFileCv,
            UrlHoSoNangLucSo = hoSo.UrlHoSoNangLucSo,
            CoFileCv = hoSo.TenFileCv is not null || hoSo.DuLieuFileCv is { Length: > 0 } || !string.IsNullOrWhiteSpace(hoSo.FileKey),
            TenFileCv = hoSo.TenFileCv,
            KichThuocFileCv = hoSo.KichThuocFileCv,
            KyNangs = kyNangs,
            KinhNghiems = kinhNghiems,
            ChungChis = chungChis,
            NgayTao = hoSo.NgayTao,
            NgaySua = hoSo.NgaySua
        };
    }

    private static List<string> DocMang(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<string>();
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
    }
}
