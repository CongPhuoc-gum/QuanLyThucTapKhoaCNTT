using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Users;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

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

    private string MatKhauMacDinh => _configuration["Auth:DefaultPassword"] ?? "Ojt@2026";

    public async Task<PagedResult<NguoiDungResponse>> DanhSachAsync(NguoiDungQuery query, CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.NguoiDungs.AsNoTracking()
            .Include(n => n.SinhVien)
            .Include(n => n.GiangVien)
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
        var now = DateTime.UtcNow;

        var nguoiDung = new NguoiDung
        {
            HoTen = request.HoTen.Trim(),
            Email = email,
            VaiTro = request.VaiTro,
            MatKhauHash = BCrypt.Net.BCrypt.HashPassword(matKhau),
            PhaiDoiMatKhau = true,
            SoDienThoai = request.SoDienThoai,
            GioiTinh = request.GioiTinh,
            NgaySinh = request.NgaySinh,
            Cccd = request.Cccd,
            DiaChiThuongTru = request.DiaChiThuongTru,
            TrangThai = TrangThaiNguoiDung.HoatDong,
            NgayCapTaiKhoan = DateOnly.FromDateTime(now),
            NgayTao = now
        };

        // Giáo vụ cấp tài khoản thì lưu vết giáo vụ đó
        if (_currentUser.VaiTro == VaiTro.GiaoVu)
        {
            nguoiDung.MaGiaoVuCap = await _db.GiaoVus
                .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
                .Select(g => g.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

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
            giaTriMoi: new { nguoiDung.Email, nguoiDung.HoTen, nguoiDung.VaiTro, Cccd = Mask.Cccd(nguoiDung.Cccd) },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return new TaoNguoiDungResponse
        {
            MaNguoiDung = nguoiDung.Id,
            Email = nguoiDung.Email,
            VaiTro = nguoiDung.VaiTro,
            PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
            MatKhauBanDau = matKhau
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

        var truoc = new { nguoiDung.HoTen, nguoiDung.SoDienThoai, nguoiDung.DiaChiThuongTru };

        nguoiDung.HoTen = request.HoTen.Trim();
        nguoiDung.SoDienThoai = request.SoDienThoai;
        nguoiDung.GioiTinh = request.GioiTinh;
        nguoiDung.NgaySinh = request.NgaySinh;
        nguoiDung.DiaChiThuongTru = request.DiaChiThuongTru;
        if (!string.IsNullOrWhiteSpace(request.AnhDaiDien))
            nguoiDung.AnhDaiDien = request.AnhDaiDien;

        CapNhatHoSo(nguoiDung, request.HoSo);

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.NguoiDung, nguoiDung.Id,
            moTa: "Cập nhật thông tin người dùng",
            giaTriCu: truoc,
            giaTriMoi: new { nguoiDung.HoTen, nguoiDung.SoDienThoai, nguoiDung.DiaChiThuongTru },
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

        for (var i = 0; i < request.DanhSach.Count; i++)
        {
            try
            {
                await TaoAsync(request.DanhSach[i], cancellationToken);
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
        await _db.SaveChangesAsync(cancellationToken);
        ketQua.MaLanImport = lanImport.Id;

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.LanImport, lanImport.Id,
            moTa: $"Import tài khoản từ file {lanImport.TenFile}",
            giaTriMoi: new { lanImport.TenFile, ketQua.TongSoDong, ketQua.ThanhCong, ketQua.ThatBai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return ketQua;
    }

    // ---------------------------------------------------------------------

    private async Task TaoHoSoAsync(NguoiDung nguoiDung, TaoNguoiDungRequest request, CancellationToken cancellationToken)
    {
        var hoSo = request.HoSo ?? new HoSoRequest();

        switch (request.VaiTro)
        {
            case VaiTro.SinhVien:
            {
                var maSo = hoSo.MaSoSinhVien?.Trim();
                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số sinh viên không được để trống.", 422);

                if (await _db.SinhViens.AnyAsync(s => s.MaSoSinhVien == maSo, cancellationToken))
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
                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số giảng viên không được để trống.", 422);

                if (await _db.GiangViens.AnyAsync(g => g.MaSoGiangVien == maSo, cancellationToken))
                    throw AppException.Conflict($"Mã số giảng viên {maSo} đã tồn tại.");

                _db.GiangViens.Add(new GiangVien
                {
                    MaNguoiDung = nguoiDung.Id,
                    MaSoGiangVien = maSo,
                    HocVi = hoSo.HocVi,
                    BoMon = hoSo.BoMon,
                    ChuyenMon = hoSo.ChuyenMon,
                    SoSinhVienToiDa = hoSo.SoSinhVienToiDa
                });
                break;
            }

            case VaiTro.GiaoVu:
            {
                var maSo = hoSo.MaSoCanBo?.Trim();
                if (string.IsNullOrWhiteSpace(maSo))
                    throw new AppException("Mã số cán bộ không được để trống.", 422);

                if (await _db.GiaoVus.AnyAsync(g => g.MaSoCanBo == maSo, cancellationToken))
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

                if (!await _db.DoanhNghieps.AnyAsync(d => d.Id == hoSo.MaDoanhNghiep, cancellationToken))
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

        if (vaiTro == VaiTro.GiangVien && !email.EndsWith("@gv.ute.udn.vn"))
            throw new AppException("Email giảng viên phải có đuôi @gv.ute.udn.vn.", 422);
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
            ChucVu = n.GiaoVu?.ChucVu,
            MaDoanhNghiep = n.NhanVienDn?.MaDoanhNghiep,
            TenDoanhNghiep = n.NhanVienDn?.DoanhNghiep?.TenDoanhNghiep,
            ChucDanh = n.NhanVienDn?.ChucDanh,
            SoSinhVienHuongDanToiDa = n.NhanVienDn?.SoSinhVienHuongDanToiDa,
            VaiTroNoiBo = n.NhanVienDn?.VaiTroNoiBo
        }
    };
}
