using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Users;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Audit;

namespace Ojt.Infrastructure.Users;

/// <summary>Quản lý tài khoản người dùng (P1.4 – P1.7).</summary>
public class UserService : IUserService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IConfiguration _configuration;

    public UserService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit, IConfiguration configuration)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _configuration = configuration;
    }

    private string MatKhauMacDinh => _configuration["Auth:DefaultPassword"] ?? "Abc123456@";

    public async Task<PagedResult<NguoiDungResponse>> DanhSachAsync(NguoiDungQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.NguoiDungs.AsNoTracking()
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
            .Include(n => n.GiaoVu)
            .Include(n => n.NhanVienDn).ThenInclude(x => x!.DoanhNghiep)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.VaiTro))
            q = q.Where(n => n.VaiTro == query.VaiTro);

        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(n => n.TrangThai == query.TrangThai);

        if (query.PhaiDoiMatKhau.HasValue)
            q = q.Where(n => n.PhaiDoiMatKhau == query.PhaiDoiMatKhau.Value);

        if (!string.IsNullOrWhiteSpace(query.TuKhoa))
        {
            var tk = query.TuKhoa.Trim().ToLower();
            q = q.Where(n => n.HoTen.ToLower().Contains(tk) || n.Email.Contains(tk));
        }

        var total = await q.CountAsync(cancellationToken);

        var items = await q
            .OrderBy(n => n.HoTen)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<NguoiDungResponse>
        {
            Items = items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<NguoiDungResponse> ChiTietAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs.AsNoTracking()
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
            .Include(n => n.NhanVienDn).ThenInclude(x => x!.DoanhNghiep)
            .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        return Map(nguoiDung);
    }

    public async Task<TaoNguoiDungResponse> TaoAsync(TaoNguoiDungRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        KiemTraEmailTheoVaiTro(email, request.VaiTro);

        if (await _db.NguoiDungs.AnyAsync(n => n.Email == email, cancellationToken))
            throw AppException.Conflict("Email đã được sử dụng.");

        if (!string.IsNullOrWhiteSpace(request.Cccd) &&
            await _db.NguoiDungs.AnyAsync(n => n.Cccd == request.Cccd, cancellationToken))
            throw AppException.Conflict("CCCD đã được sử dụng.");

        var matKhau = string.IsNullOrWhiteSpace(request.MatKhau) ? MatKhauMacDinh : request.MatKhau;

        // Giáo vụ cấp tài khoản thì lưu vết giáo vụ đó
        string? maGiaoVuCap = null;
        if (_currentUser.VaiTro == VaiTro.GiaoVu)
        {
            maGiaoVuCap = await _db.GiaoVus
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var nguoiDung = TaoNguoiDungEntity(request, email, BCrypt.Net.BCrypt.HashPassword(matKhau), maGiaoVuCap);

        await TaoHoSoAsync(nguoiDung, request, cancellationToken);

        _db.NguoiDungs.Add(nguoiDung);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            // Một dòng import lỗi không được để entity "Added" nằm lại trong change tracker,
            // nếu không các dòng sau sẽ ghi lại đúng bản ghi lỗi đó.
            foreach (var entry in _db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                entry.State = EntityState.Detached;

            throw AppException.Conflict(MoTaDuLieuTrung(ex));
        }

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.NguoiDung, nguoiDung.Id,
            moTa: $"Cấp tài khoản {nguoiDung.VaiTro}",
            giaTriMoi: new { nguoiDung.Email, nguoiDung.HoTen, nguoiDung.VaiTro, nguoiDung.VaiTroPhu, Cccd = Mask.Cccd(nguoiDung.Cccd) },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new TaoNguoiDungResponse
        {
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            VaiTroPhu = nguoiDung.VaiTroPhu,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            MatKhauBanDau = matKhau
        };
    }

    /// <summary>Giáo vụ/Admin chỉ được cấp lại mật khẩu cho tài khoản SinhVien.</summary>
    public async Task<TaoNguoiDungResponse> DatLaiMatKhauChoSinhVienAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");
        if (nguoiDung.VaiTro != VaiTro.SinhVien)
            throw AppException.Forbidden("Giáo vụ chỉ được cấp lại mật khẩu cho sinh viên.");
        return await DatLaiMatKhauAsync(maNguoiDung, cancellationToken);
    }

    public async Task<TaoNguoiDungResponse> DatLaiMatKhauAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs
            .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        nguoiDung.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(MatKhauMacDinh);
        // Demo: trả về mật khẩu mặc định để giáo vụ gửi ngay, người dùng tự đổi sau.
        nguoiDung.PhaiDoiMatKhau = false;
        nguoiDung.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Đặt lại mật khẩu về mặc định",
            giaTriMoi: new { nguoiDung.Email, nguoiDung.VaiTro },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new TaoNguoiDungResponse
        {
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            VaiTroPhu = nguoiDung.VaiTroPhu,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            MatKhauBanDau = MatKhauMacDinh
        };
    }

    public async Task<NguoiDungResponse> SuaAsync(string maNguoiDung, SuaNguoiDungRequest request, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
            .Include(n => n.GiaoVu)
            .Include(n => n.NhanVienDn).ThenInclude(x => x!.DoanhNghiep)
            .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        var truoc = new { nguoiDung.HoTen, nguoiDung.SoDienThoai, nguoiDung.DiaChiThuongTru, nguoiDung.VaiTro, nguoiDung.VaiTroPhu };

        // Đổi vai trò chính: chỉ Admin (chính), không tự đổi của mình, không chuyển sang SinhVien/NhanVienDN
        // (hai nhóm đó cần hồ sơ sinh_vien/nhan_vien_dn riêng — tạo tài khoản mới thay vì đổi).
        var vaiTroMoi = string.IsNullOrWhiteSpace(request.VaiTro) ? null : request.VaiTro.Trim();
        if (vaiTroMoi is not null && vaiTroMoi != nguoiDung.VaiTro)
        {
            if (!string.Equals(_currentUser.VaiTro, VaiTro.Admin, StringComparison.Ordinal))
                throw AppException.Forbidden("Chỉ Admin được đổi vai trò chính của tài khoản.");
            if (nguoiDung.Id == _currentUser.MaNguoiDung)
                throw new AppException("Không thể tự đổi vai trò chính của chính mình.", 422);
            if (vaiTroMoi is not (VaiTro.GiangVien or VaiTro.GiaoVu or VaiTro.Admin
                or VaiTro.LanhDaoKhoa or VaiTro.TrungKhoa or VaiTro.TrungBoMon))
                throw new AppException(
                    "Không chuyển trực tiếp sang vai trò SinhVien/NhanVienDN bằng chức năng này; hãy tạo tài khoản mới kèm hồ sơ tương ứng.",
                    422);
            nguoiDung.VaiTro = vaiTroMoi;
            // Vai trò phụ chỉ hợp lệ khi vai trò chính là GiangVien/GiaoVu/Admin — chuyển sang lãnh đạo thì bỏ phụ cũ.
            if (vaiTroMoi is VaiTro.LanhDaoKhoa or VaiTro.TrungKhoa or VaiTro.TrungBoMon)
                nguoiDung.VaiTroPhu = null;
        }

        nguoiDung.HoTen = request.HoTen.Trim();
        nguoiDung.SoDienThoai = request.SoDienThoai;
        nguoiDung.GioiTinh = request.GioiTinh;
        nguoiDung.NgaySinh = request.NgaySinh;
        nguoiDung.DiaChiThuongTru = request.DiaChiThuongTru;
        if (!string.IsNullOrWhiteSpace(request.AnhDaiDien))
            nguoiDung.AnhDaiDien = request.AnhDaiDien;

        await CapNhatMaSoAsync(nguoiDung, request.HoSo, cancellationToken);
        CapNhatHoSo(nguoiDung, request.HoSo);

        // null = giữ nguyên; chuỗi rỗng = bỏ hết vai trò phụ.
        if (request.VaiTroPhu is not null)
            nguoiDung.VaiTroPhu = ChuanHoaVaiTroPhu(request.VaiTroPhu, nguoiDung.VaiTro);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Cập nhật thông tin người dùng",
            giaTriCu: truoc,
            giaTriMoi: new { nguoiDung.HoTen, nguoiDung.SoDienThoai, nguoiDung.DiaChiThuongTru, nguoiDung.VaiTro, nguoiDung.VaiTroPhu },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(nguoiDung);
    }

    public async Task KhoaAsync(string maNguoiDung, KhoaTaiKhoanRequest request, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        if (nguoiDung.TrangThai == TrangThaiNguoiDung.DaKhoa)
            throw AppException.Conflict("Tài khoản đã bị khóa.");

        if (nguoiDung.Id == _currentUser.MaNguoiDung)
            throw new AppException("Không thể tự khóa tài khoản của chính mình.", 422);

        nguoiDung.TrangThai = TrangThaiNguoiDung.DaKhoa;
        nguoiDung.NgayKhoa = DateTime.UtcNow;
        nguoiDung.LyDoKhoa = request.LyDo.Trim();
        nguoiDung.MaNguoiKhoa = _currentUser.MaNguoiDung;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Khóa tài khoản",
            giaTriCu: new { TrangThai = TrangThaiNguoiDung.HoatDong },
            giaTriMoi: new { nguoiDung.TrangThai, request.LyDo },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task MoKhoaAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        var nguoiDung = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        if (nguoiDung.TrangThai == TrangThaiNguoiDung.HoatDong)
            throw AppException.Conflict("Tài khoản đang ở trạng thái hoạt động.");

        var truoc = nguoiDung.TrangThai;
        nguoiDung.TrangThai = TrangThaiNguoiDung.HoatDong;
        nguoiDung.NgayKhoa = null;
        nguoiDung.LyDoKhoa = null;
        nguoiDung.MaNguoiKhoa = null;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.MoHan, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Mở khóa tài khoản",
            giaTriCu: new { TrangThai = truoc },
            giaTriMoi: new { TrangThai = nguoiDung.TrangThai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task XoaAsync(string maNguoiDung, CancellationToken cancellationToken = default)
    {
        if (maNguoiDung == _currentUser.MaNguoiDung)
            throw new AppException("Không thể xóa tài khoản của chính mình.", 422);

        var nguoiDung = await _db.NguoiDungs
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
            .Include(n => n.GiaoVu)
            .Include(n => n.NhanVienDn)
            .FirstOrDefaultAsync(n => n.Id == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy người dùng.");

        var now = DateTime.UtcNow;
        nguoiDung.DaXoa = true;
        nguoiDung.NgaySua = now;
        nguoiDung.Email = $"da-xoa-{nguoiDung.Id}@removed.local";

        foreach (var hoSo in new BaseEntity?[] { nguoiDung.SinhVien, nguoiDung.GiangVien, nguoiDung.GiaoVu, nguoiDung.NhanVienDn })
        {
            if (hoSo is null) continue;
            hoSo.DaXoa = true;
            hoSo.NgaySua = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Xóa mềm tài khoản",
            giaTriCu: new { nguoiDung.HoTen, Email = Mask.Email(nguoiDung.Email) },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    public async Task<ImportNguoiDungResponse> ImportAsync(ImportNguoiDungRequest request, CancellationToken cancellationToken = default)
    {
        var ketQua = new ImportNguoiDungResponse { TongSoDong = request.DanhSach.Count };

        // Nạp trước dữ liệu kiểm tra trùng trong một lượt thay vì 4-6 truy vấn mỗi dòng.
        // Đây là điểm quyết định tốc độ khi import vài trăm dòng qua mạng.
        var emailsDaCo = new HashSet<string>(
            await _db.NguoiDungs.AsNoTracking().Select(n => n.Email).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var cccdDaCo = new HashSet<string>(
            await _db.NguoiDungs.AsNoTracking()
                .Where(n => n.Cccd != null)
                .Select(n => n.Cccd!)
                .ToListAsync(cancellationToken));

        var maSoSinhVienDaCo = new HashSet<string>(
            await _db.SinhViens.AsNoTracking().Select(s => s.MaSoSinhVien).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var maSoGiangVienDaCo = new HashSet<string>(
            await _db.GiangViens.AsNoTracking().Select(g => g.MaSoGiangVien).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var maSoCanBoDaCo = new HashSet<string>(
            await _db.GiaoVus.AsNoTracking().Select(g => g.MaSoCanBo).ToListAsync(cancellationToken),
            StringComparer.OrdinalIgnoreCase);

        var doanhNghiepDaCo = new HashSet<string>(
            await _db.DoanhNghieps.AsNoTracking().Select(d => d.Id).ToListAsync(cancellationToken));

        string? maGiaoVuCap = null;
        if (_currentUser.VaiTro == VaiTro.GiaoVu)
        {
            maGiaoVuCap = await _db.GiaoVus
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Mật khẩu ban đầu dùng chung nên chỉ cần băm một lần cho cả lô.
        var matKhauHashDaTinh = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var i = 0; i < request.DanhSach.Count; i++)
        {
            var yeuCau = request.DanhSach[i];
            try
            {
                var email = yeuCau.Email.Trim().ToLowerInvariant();
                KiemTraEmailTheoVaiTro(email, yeuCau.VaiTro);

                if (emailsDaCo.Contains(email))
                {
                    if (request.BoQuaDaTonTai)
                    {
                        ketQua.BoQua++;
                        ketQua.DaBoQua.Add($"Dòng {i + 1}: {email} đã tồn tại — giữ nguyên tài khoản gốc.");
                        continue;
                    }

                    throw AppException.Conflict("Email đã được sử dụng.");
                }

                if (!string.IsNullOrWhiteSpace(yeuCau.Cccd) && cccdDaCo.Contains(yeuCau.Cccd))
                    throw AppException.Conflict("CCCD đã được sử dụng.");

                var matKhau = string.IsNullOrWhiteSpace(yeuCau.MatKhau) ? MatKhauMacDinh : yeuCau.MatKhau;
                if (!matKhauHashDaTinh.TryGetValue(matKhau, out var matKhauHash))
                {
                    matKhauHash = BCrypt.Net.BCrypt.HashPassword(matKhau);
                    matKhauHashDaTinh[matKhau] = matKhauHash;
                }

                var nguoiDung = TaoNguoiDungEntity(yeuCau, email, matKhauHash, maGiaoVuCap);

                await TaoHoSoAsync(
                    nguoiDung, yeuCau, cancellationToken,
                    maSoSinhVienDaCo, maSoGiangVienDaCo, maSoCanBoDaCo, doanhNghiepDaCo,
                    tuSinhMaSo: true);

                _db.NguoiDungs.Add(nguoiDung);
                emailsDaCo.Add(email);

                if (!string.IsNullOrWhiteSpace(yeuCau.Cccd))
                    cccdDaCo.Add(yeuCau.Cccd);

                _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
                    HanhDong.Them, TenBang.NguoiDung, nguoiDung.Id,
                    moTa: $"Cấp tài khoản {nguoiDung.VaiTro} (import)",
                    giaTriMoi: new { nguoiDung.Email, nguoiDung.HoTen, nguoiDung.VaiTro, nguoiDung.VaiTroPhu, Cccd = Mask.Cccd(nguoiDung.Cccd) },
                    maNguoiDung: _currentUser.MaNguoiDung,
                    ip: _currentUser.IpAddress));

                ketQua.ThanhCong++;
            }
            catch (Exception ex)
            {
                ketQua.ThatBai++;
                ketQua.Loi.Add($"Dòng {i + 1}: {ex.Message}");
            }
        }

        var tenFile = string.IsNullOrWhiteSpace(request.TenFile) ? "api-import" : request.TenFile.Trim();

        var lanImport = new LanImport
        {
            TenFile = tenFile.Length > 255 ? tenFile[..255] : tenFile,
            LoaiDuLieu = "nguoi_dung",
            TongSoDong = ketQua.TongSoDong,
            ThanhCong = ketQua.ThanhCong,
            ThatBai = ketQua.ThatBai,
            NguoiThucHien = _currentUser.MaNguoiDung,
            NgayThucHien = DateTime.UtcNow
        };

        _db.LanImports.Add(lanImport);
        _db.NhatKyHeThongs.Add(AuditLogger.TaoBanGhi(
            HanhDong.Them, TenBang.LanImport, lanImport.Id,
            moTa: $"Import tài khoản từ file {lanImport.TenFile}",
            giaTriMoi: new { lanImport.TenFile, ketQua.TongSoDong, ketQua.ThanhCong, ketQua.ThatBai, ketQua.BoQua },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress));

        try
        {
            // Ghi cả tài khoản, hồ sơ, audit và lan_import trong một lần SaveChanges.
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Hiếm: dữ liệu bị chèn ngang giữa lúc kiểm tra và lúc ghi (unique ở CSDL).
            // Bỏ lô đã thêm rồi chạy lại từng dòng để vẫn báo lỗi đúng dòng.
            foreach (var entry in _db.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                entry.State = EntityState.Detached;

            ketQua.ThanhCong = 0;
            ketQua.ThatBai = 0;
            ketQua.BoQua = 0;
            ketQua.Loi.Clear();
            ketQua.DaBoQua.Clear();

            for (var i = 0; i < request.DanhSach.Count; i++)
            {
                try
                {
                    await TaoAsync(request.DanhSach[i], cancellationToken);
                    ketQua.ThanhCong++;
                }
                catch (Exception ex) when (request.BoQuaDaTonTai && LaLoiEmailDaTonTai(ex))
                {
                    ketQua.BoQua++;
                    ketQua.DaBoQua.Add($"Dòng {i + 1}: email đã tồn tại — giữ nguyên tài khoản gốc.");
                }
                catch (Exception ex)
                {
                    ketQua.ThatBai++;
                    ketQua.Loi.Add($"Dòng {i + 1}: {ex.Message}");
                }
            }

            lanImport = new LanImport
            {
                Id = lanImport.Id,
                TenFile = lanImport.TenFile,
                LoaiDuLieu = lanImport.LoaiDuLieu,
                TongSoDong = ketQua.TongSoDong,
                ThanhCong = ketQua.ThanhCong,
                ThatBai = ketQua.ThatBai,
                NguoiThucHien = lanImport.NguoiThucHien,
                NgayThucHien = lanImport.NgayThucHien
            };
            _db.LanImports.Add(lanImport);
            await _db.SaveChangesAsync(cancellationToken);

            await _audit.GhiAsync(
                HanhDong.Them, TenBang.LanImport, lanImport.Id,
                moTa: $"Import tài khoản từ file {lanImport.TenFile}",
                giaTriMoi: new { lanImport.TenFile, ketQua.TongSoDong, ketQua.ThanhCong, ketQua.ThatBai, ketQua.BoQua },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);
        }

        ketQua.MaLanImport = lanImport.Id;
        return ketQua;
    }

    private static bool LaLoiEmailDaTonTai(Exception ex)
        => ex is AppException app && app.StatusCode == 409 && app.Message.Contains("Email", StringComparison.OrdinalIgnoreCase);

    // ---------------------------------------------------------------------

    private static NguoiDung TaoNguoiDungEntity(
        TaoNguoiDungRequest request, string email, string matKhauHash, string? maGiaoVuCap)
    {
        var now = DateTime.UtcNow;
        return new NguoiDung
        {
            HoTen = request.HoTen.Trim(),
            Email = email,
            VaiTro = request.VaiTro,
            VaiTroPhu = ChuanHoaVaiTroPhu(request.VaiTroPhu, request.VaiTro),
            MatKhauHash = matKhauHash,
            // Demo: dùng ngay mật khẩu mặc định, người dùng tự đổi trong "Tài khoản của tôi".
            PhaiDoiMatKhau = false,
            SoDienThoai = request.SoDienThoai,
            GioiTinh = request.GioiTinh,
            NgaySinh = request.NgaySinh,
            Cccd = request.Cccd,
            DiaChiThuongTru = request.DiaChiThuongTru,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            NgayCapTaiKhoan = DateOnly.FromDateTime(now),
            MaGiaoVuCap = maGiaoVuCap,
            NgayTao = now
        };
    }

    /// <summary>
    /// Chuẩn hoá và kiểm tra vai trò phụ. Hiện chỉ cho phép vai trò lãnh đạo
    /// (LanhDaoKhoa/TrungKhoa/TrungBoMon) và phải khác vai trò chính — nhờ vậy
    /// không phát sinh hồ sơ 1-1 thứ hai (sinh viên/giáo vụ/doanh nghiệp).
    /// </summary>
    private static string? ChuanHoaVaiTroPhu(string? vaiTroPhu, string vaiTroChinh)
    {
        var ds = VaiTro.TachVaiTroPhu(vaiTroPhu);
        if (ds.Length == 0) return null;

        // Chỉ tài khoản đã có hồ sơ (GV/Giáo vụ/Admin) mới được kiêm nhiệm lãnh đạo.
        // Sinh viên/doanh nghiệp không nhận vai trò phụ để tránh mở nhầm quyền đọc.
        if (vaiTroChinh is not (VaiTro.GiangVien or VaiTro.GiaoVu or VaiTro.Admin))
            throw new AppException(
                "Chỉ tài khoản Giảng viên, Giáo vụ hoặc Quản trị mới được gắn vai trò phụ lãnh đạo.",
                422,
                new Dictionary<string, string[]>
                {
                    ["vaiTroPhu"] = new[] { "Vai trò phụ chỉ áp dụng cho Giảng viên/Giáo vụ/Quản trị." }
                });

        var loi = new Dictionary<string, string[]>();
        foreach (var vaiTro in ds)
        {
            if (!VaiTro.TatCa.Contains(vaiTro, StringComparer.Ordinal))
            {
                loi["vaiTroPhu"] = new[] { $"Vai trò phụ '{vaiTro}' không hợp lệ." };
                break;
            }

            if (string.Equals(vaiTro, vaiTroChinh, StringComparison.Ordinal))
            {
                loi["vaiTroPhu"] = new[] { "Vai trò phụ phải khác vai trò chính." };
                break;
            }

            if (!VaiTro.LaLanhDao(vaiTro))
            {
                loi["vaiTroPhu"] = new[] { "Vai trò phụ hiện chỉ hỗ trợ LanhDaoKhoa, TrungKhoa hoặc TrungBoMon." };
                break;
            }
        }

        if (loi.Count > 0)
            throw new AppException("Vai trò phụ không hợp lệ.", 422, loi);

        return string.Join(",", ds);
    }

    /// <summary>
    /// Sinh mã số tạm từ phần trước @ của email (vd. htmle@ute.udn.vn → HTMLE).
    /// Chỉ dùng khi import giảng viên/giáo vụ chưa có mã số chính thức; mã sinh ra
    /// không trùng với mã đã có trong lô hoặc trong CSDL.
    /// </summary>
    private static string TaoMaSoTuEmail(string email, HashSet<string> daCo)
    {
        var local = email.Split('@')[0];
        var goc = new string(local.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(goc)) goc = "NGUOIDUNG";
        if (goc.Length > 15) goc = goc[..15];

        var ma = goc;
        var thuTu = 1;
        while (daCo.Contains(ma))
        {
            thuTu++;
            var hauTo = thuTu.ToString();
            var giuLai = Math.Max(1, 15 - hauTo.Length);
            ma = goc[..Math.Min(goc.Length, giuLai)] + hauTo;
        }

        return ma;
    }

    private async Task TaoHoSoAsync(
        NguoiDung nguoiDung,
        TaoNguoiDungRequest request,
        CancellationToken cancellationToken,
        HashSet<string>? maSoSinhVienDaCo = null,
        HashSet<string>? maSoGiangVienDaCo = null,
        HashSet<string>? maSoCanBoDaCo = null,
        HashSet<string>? doanhNghiepDaCo = null,
        bool tuSinhMaSo = false)
    {
        var hoSo = request.HoSo ?? new HoSoRequest();

        switch (request.VaiTro)
        {
            case VaiTro.SinhVien:
            {
                var maSo = hoSo.MaSoSinhVien?.Trim();
                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số sinh viên không được để trống.", 422);

                var trung = maSoSinhVienDaCo is not null
                    ? !maSoSinhVienDaCo.Add(maSo)
                    : await _db.SinhViens.AnyAsync(s => s.MaSoSinhVien == maSo, cancellationToken);

                if (trung)
                    throw AppException.Conflict($"Mã số sinh viên {maSo} đã tồn tại.");

                _db.SinhViens.Add(new SinhVien
                {
                    MaNguoiDung = nguoiDung.Id,
                    MaSoSinhVien = maSo,
                    Lop = hoSo.Lop,
                    Khoa = hoSo.Khoa,
                    NganhHoc = hoSo.NganhHoc,
                    HeDaoTao = hoSo.HeDaoTao,
                    DiemTichLuy = hoSo.DiemTichLuy
                });
                break;
            }

            case VaiTro.GiangVien:
            {
                var maSo = hoSo.MaSoGiangVien?.Trim();
                if (string.IsNullOrWhiteSpace(maSo) && tuSinhMaSo && maSoGiangVienDaCo is not null)
                    maSo = TaoMaSoTuEmail(nguoiDung.Email, maSoGiangVienDaCo);

                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số giảng viên không được để trống.", 422);

                var trung = maSoGiangVienDaCo is not null
                    ? !maSoGiangVienDaCo.Add(maSo)
                    : await _db.GiangViens.AnyAsync(g => g.MaSoGiangVien == maSo, cancellationToken);

                if (trung)
                    throw AppException.Conflict($"Mã số giảng viên {maSo} đã tồn tại.");

                _db.GiangViens.Add(new GiangVien
                {
                    MaNguoiDung = nguoiDung.Id,
                    MaSoGiangVien = maSo,
                    HocVi = hoSo.HocVi,
                    BoMon = hoSo.BoMon,
                    ChuyenMon = hoSo.ChuyenMon,
                    ChucVu = hoSo.ChucVu,
                    SoSinhVienToiDa = hoSo.SoSinhVienToiDa
                });
                break;
            }

            case VaiTro.GiaoVu:
            {
                var maSo = hoSo.MaSoCanBo?.Trim();
                if (string.IsNullOrWhiteSpace(maSo) && tuSinhMaSo && maSoCanBoDaCo is not null)
                    maSo = TaoMaSoTuEmail(nguoiDung.Email, maSoCanBoDaCo);

                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số cán bộ không được để trống.", 422);

                var trung = maSoCanBoDaCo is not null
                    ? !maSoCanBoDaCo.Add(maSo)
                    : await _db.GiaoVus.AnyAsync(g => g.MaSoCanBo == maSo, cancellationToken);

                if (trung)
                    throw AppException.Conflict($"Mã số cán bộ {maSo} đã tồn tại.");

                _db.GiaoVus.Add(new GiaoVu
                {
                    MaNguoiDung = nguoiDung.Id,
                    MaSoCanBo = maSo,
                    BoPhan = hoSo.BoPhan,
                    ChucVu = hoSo.ChucVu
                });
                break;
            }

            case VaiTro.NhanVienDN:
            {
                if (string.IsNullOrWhiteSpace(hoSo.MaDoanhNghiep))
                    throw new AppException("Doanh nghiệp không được để trống.", 422);

                var coDoanhNghiep = doanhNghiepDaCo is not null
                    ? doanhNghiepDaCo.Contains(hoSo.MaDoanhNghiep)
                    : await _db.DoanhNghieps.AnyAsync(d => d.Id == hoSo.MaDoanhNghiep, cancellationToken);

                if (!coDoanhNghiep)
                    throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

                var vaiTroNoiBo = string.IsNullOrWhiteSpace(hoSo.VaiTroNoiBo)
                    ? VaiTroNoiBo.CaHai
                    : hoSo.VaiTroNoiBo.Trim();

                if (!VaiTroNoiBo.HopLe(vaiTroNoiBo))
                    throw new AppException(
                        "Loại nhân viên doanh nghiệp không hợp lệ.",
                        422,
                        new Dictionary<string, string[]>
                        {
                            ["vaiTroNoiBo"] = new[] { "Loại nhân viên phải là HR, Mentor hoặc CaHai." }
                        });

                _db.NhanVienDns.Add(new NhanVienDn
                {
                    MaNguoiDung = nguoiDung.Id,
                    MaDoanhNghiep = hoSo.MaDoanhNghiep,
                    ChucDanh = hoSo.ChucDanh,
                    BoPhan = hoSo.BoPhan,
                    SoSinhVienHuongDanToiDa = hoSo.SoSinhVienHuongDanToiDa,
                    VaiTroNoiBo = vaiTroNoiBo
                });
                break;
            }

            case VaiTro.Admin:
            case VaiTro.LanhDaoKhoa:
            case VaiTro.TrungKhoa:
            case VaiTro.TrungBoMon:
                // Không có bảng hồ sơ riêng
                break;

            default:
                throw new AppException("Vai trò không hợp lệ.", 422);
        }
    }

    /// <summary>
    /// Cho phép cập nhật mã số hồ sơ khi Khoa cấp mã chính thức (import tạm sinh mã từ email).
    /// Kiểm tra trùng với hồ sơ khác trước khi ghi.
    /// </summary>
    private async Task CapNhatMaSoAsync(
        NguoiDung nguoiDung, HoSoRequest? hoSo, CancellationToken cancellationToken)
    {
        if (hoSo is null) return;

        if (nguoiDung.SinhVien is not null && !string.IsNullOrWhiteSpace(hoSo.MaSoSinhVien))
        {
            var ma = hoSo.MaSoSinhVien.Trim();
            if (ma != nguoiDung.SinhVien.MaSoSinhVien)
            {
                if (await _db.SinhViens.AnyAsync(
                        s => s.MaSoSinhVien == ma && s.Id != nguoiDung.SinhVien.Id, cancellationToken))
                    throw AppException.Conflict($"Mã số sinh viên {ma} đã tồn tại.");

                nguoiDung.SinhVien.MaSoSinhVien = ma;
            }
        }

        if (nguoiDung.GiangVien is not null && !string.IsNullOrWhiteSpace(hoSo.MaSoGiangVien))
        {
            var ma = hoSo.MaSoGiangVien.Trim();
            if (ma != nguoiDung.GiangVien.MaSoGiangVien)
            {
                if (await _db.GiangViens.AnyAsync(
                        g => g.MaSoGiangVien == ma && g.Id != nguoiDung.GiangVien.Id, cancellationToken))
                    throw AppException.Conflict($"Mã số giảng viên {ma} đã tồn tại.");

                nguoiDung.GiangVien.MaSoGiangVien = ma;
            }
        }

        if (nguoiDung.GiaoVu is not null && !string.IsNullOrWhiteSpace(hoSo.MaSoCanBo))
        {
            var ma = hoSo.MaSoCanBo.Trim();
            if (ma != nguoiDung.GiaoVu.MaSoCanBo)
            {
                if (await _db.GiaoVus.AnyAsync(
                        g => g.MaSoCanBo == ma && g.Id != nguoiDung.GiaoVu.Id, cancellationToken))
                    throw AppException.Conflict($"Mã số cán bộ {ma} đã tồn tại.");

                nguoiDung.GiaoVu.MaSoCanBo = ma;
            }
        }
    }

    private static void CapNhatHoSo(NguoiDung nguoiDung, HoSoRequest? hoSo)
    {
        if (hoSo is null) return;

        if (nguoiDung.SinhVien is not null)
        {
            nguoiDung.SinhVien.Lop = hoSo.Lop ?? nguoiDung.SinhVien.Lop;
            nguoiDung.SinhVien.Khoa = hoSo.Khoa ?? nguoiDung.SinhVien.Khoa;
            nguoiDung.SinhVien.NganhHoc = hoSo.NganhHoc ?? nguoiDung.SinhVien.NganhHoc;
            nguoiDung.SinhVien.HeDaoTao = hoSo.HeDaoTao ?? nguoiDung.SinhVien.HeDaoTao;
            nguoiDung.SinhVien.DiemTichLuy = hoSo.DiemTichLuy ?? nguoiDung.SinhVien.DiemTichLuy;
        }

        if (nguoiDung.GiangVien is not null)
        {
            nguoiDung.GiangVien.HocVi = hoSo.HocVi ?? nguoiDung.GiangVien.HocVi;
            nguoiDung.GiangVien.BoMon = hoSo.BoMon ?? nguoiDung.GiangVien.BoMon;
            nguoiDung.GiangVien.ChuyenMon = hoSo.ChuyenMon ?? nguoiDung.GiangVien.ChuyenMon;
            nguoiDung.GiangVien.ChucVu = hoSo.ChucVu ?? nguoiDung.GiangVien.ChucVu;
            nguoiDung.GiangVien.SoSinhVienToiDa = hoSo.SoSinhVienToiDa ?? nguoiDung.GiangVien.SoSinhVienToiDa;
        }

        if (nguoiDung.GiaoVu is not null)
        {
            nguoiDung.GiaoVu.BoPhan = hoSo.BoPhan ?? nguoiDung.GiaoVu.BoPhan;
            nguoiDung.GiaoVu.ChucVu = hoSo.ChucVu ?? nguoiDung.GiaoVu.ChucVu;
        }

        if (nguoiDung.NhanVienDn is not null)
        {
            nguoiDung.NhanVienDn.ChucDanh = hoSo.ChucDanh ?? nguoiDung.NhanVienDn.ChucDanh;
            nguoiDung.NhanVienDn.BoPhan = hoSo.BoPhan ?? nguoiDung.NhanVienDn.BoPhan;
            nguoiDung.NhanVienDn.SoSinhVienHuongDanToiDa = hoSo.SoSinhVienHuongDanToiDa ?? nguoiDung.NhanVienDn.SoSinhVienHuongDanToiDa;

            if (!string.IsNullOrWhiteSpace(hoSo.VaiTroNoiBo))
            {
                var vaiTroNoiBo = hoSo.VaiTroNoiBo.Trim();
                if (!VaiTroNoiBo.HopLe(vaiTroNoiBo))
                    throw new AppException(
                        "Loại nhân viên doanh nghiệp không hợp lệ.",
                        422,
                        new Dictionary<string, string[]>
                        {
                            ["vaiTroNoiBo"] = new[] { "Loại nhân viên phải là HR, Mentor hoặc CaHai." }
                        });

                nguoiDung.NhanVienDn.VaiTroNoiBo = vaiTroNoiBo;
            }
        }
    }

    private static void KiemTraEmailTheoVaiTro(string email, string vaiTro)
    {
        if (vaiTro == VaiTro.SinhVien && !email.EndsWith("@sv.ute.udn.vn"))
            throw new AppException("Email sinh viên phải có đuôi @sv.ute.udn.vn.", 422);

        if (vaiTro == VaiTro.GiangVien &&
            !email.EndsWith("@gv.ute.udn.vn") &&
            !email.EndsWith("@ute.udn.vn"))
            throw new AppException(
                "Email giảng viên phải có đuôi @gv.ute.udn.vn hoặc @ute.udn.vn.",
                422);
    }

    /// <summary>
    /// Đổi lỗi unique của PostgreSQL thành thông báo tiếng Việt cho người dùng.
    /// Kiểm tra trước khi ghi đã bắt phần lớn trường hợp; đây là lưới an toàn cho dữ liệu
    /// bị trùng do hai request đồng thời hoặc do ràng buộc unique ở tầng CSDL.
    /// </summary>
    private static string MoTaDuLieuTrung(DbUpdateException ex)
    {
        var noiDung = ex.InnerException?.Message ?? ex.Message;

        if (noiDung.Contains("cccd", StringComparison.OrdinalIgnoreCase))
            return "CCCD đã được sử dụng.";

        if (noiDung.Contains("email", StringComparison.OrdinalIgnoreCase))
            return "Email đã được sử dụng.";

        if (noiDung.Contains("ma_so_sinh_vien", StringComparison.OrdinalIgnoreCase))
            return "Mã số sinh viên đã tồn tại.";

        if (noiDung.Contains("ma_so_giang_vien", StringComparison.OrdinalIgnoreCase))
            return "Mã số giảng viên đã tồn tại.";

        if (noiDung.Contains("ma_so_can_bo", StringComparison.OrdinalIgnoreCase))
            return "Mã số cán bộ đã tồn tại.";

        return "Dữ liệu đã tồn tại trong hệ thống.";
    }

    private static NguoiDungResponse Map(NguoiDung n) => new()
    {
        MaNguoiDung = n.Id,
        HoTen = n.HoTen,
        Email = n.Email,
        VaiTro = n.VaiTro,
        VaiTroPhu = n.VaiTroPhu,
        TrangThai = n.TrangThai,
        PhaiDoiMatKhau = n.PhaiDoiMatKhau,
        SoDienThoai = n.SoDienThoai,
        Cccd = Mask.Cccd(n.Cccd),
        NgaySinh = n.NgaySinh,
        NgayCapTaiKhoan = n.NgayCapTaiKhoan,
        NgayTao = n.NgayTao,
        HoSo = new HoSoResponse
        {
            MaSinhVien = n.SinhVien?.Id,
            MaGiangVien = n.GiangVien?.Id,
            MaNhanVien = n.NhanVienDn?.Id,
            MaGiaoVu = n.GiaoVu?.Id,
            MaSoSinhVien = n.SinhVien?.MaSoSinhVien,
            Lop = n.SinhVien?.Lop,
            Khoa = n.SinhVien?.Khoa,
            NganhHoc = n.SinhVien?.NganhHoc,
            HeDaoTao = n.SinhVien?.HeDaoTao,
            DiemTichLuy = n.SinhVien?.DiemTichLuy,
            MaSoGiangVien = n.GiangVien?.MaSoGiangVien,
            HocVi = n.GiangVien?.HocVi,
            BoMon = n.GiangVien?.BoMon ?? n.GiaoVu?.BoPhan,
            ChuyenMon = n.GiangVien?.ChuyenMon,
            SoSinhVienToiDa = n.GiangVien?.SoSinhVienToiDa,
            MaSoCanBo = n.GiaoVu?.MaSoCanBo,
            BoPhan = n.GiaoVu?.BoPhan,
            ChucVu = n.GiangVien?.ChucVu ?? n.GiaoVu?.ChucVu,
            MaDoanhNghiep = n.NhanVienDn?.MaDoanhNghiep,
            TenDoanhNghiep = n.NhanVienDn?.DoanhNghiep?.TenDoanhNghiep,
            ChucDanh = n.NhanVienDn?.ChucDanh,
            SoSinhVienHuongDanToiDa = n.NhanVienDn?.SoSinhVienHuongDanToiDa,
            VaiTroNoiBo = n.NhanVienDn?.VaiTroNoiBo
        }
    };
}
