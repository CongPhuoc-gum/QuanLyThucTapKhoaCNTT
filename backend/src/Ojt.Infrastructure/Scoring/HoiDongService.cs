using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Hội đồng chấm điểm (Đợt 3B): Trưởng bộ môn/Admin quản trị (gồm kiêm nhiệm);
/// giảng viên chỉ thấy hội đồng mình là thành viên.
/// </summary>
public class HoiDongService : IHoiDongService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public HoiDongService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private string? VaiTroQuanLy => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private bool LaDocTatCa => _currentUser.CacVaiTro.Any(v =>
        v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin or VaiTro.GiaoVu);

    private void YeuCauQuyenQuanLy()
    {
        if (VaiTroQuanLy is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được quản lý hội đồng.");
    }

    private static AppException Loi422(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    private Task<string?> LayMaGiangVienCuaToiAsync(CancellationToken cancellationToken)
        => _db.GiangViens.AsNoTracking()
            .Where(g => g.MaNguoiDung == _currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<HoiDong> LayHoiDongAsync(string maHoiDong, CancellationToken cancellationToken, bool tracked = false)
    {
        var q = tracked
            ? _db.HoiDongs.AsQueryable()
            : _db.HoiDongs.AsNoTracking().AsQueryable();
        return await q
                   .Include(h => h.ThanhViens).ThenInclude(t => t.GiangVien).ThenInclude(g => g!.NguoiDung)
                   .Include(h => h.SinhViens).ThenInclude(s => s.SinhVien).ThenInclude(s => s!.NguoiDung)
                   .FirstOrDefaultAsync(h => h.Id == maHoiDong, cancellationToken)
               ?? throw AppException.NotFound("Không tìm thấy hội đồng.");
    }

    private async Task GhiAuditAsync(
        string hanhDong, HoiDong hoiDong, string moTa, object? giaTriMoi,
        CancellationToken cancellationToken)
    {
        await _audit.GhiAsync(
            hanhDong, TenBang.HoiDong, hoiDong.Id,
            moTa: moTa,
            giaTriMoi: giaTriMoi,
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private object AuditMoi(HoiDong hd) => new
    {
        hd.MaDot,
        hd.TenHoiDong,
        hd.Phong,
        VaiTroChinh = _currentUser.VaiTro,
        VaiTroThaoTac = VaiTroQuanLy
    };

    private async Task<List<string>> KiemTraCacGiangVienAsync(
        List<string> maCacGiangVien, CancellationToken cancellationToken)
    {
        var ds = (maCacGiangVien ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (ds.Count == 0)
            throw Loi422("Hội đồng cần ít nhất 1 giảng viên thành viên.", "maCacGiangVien");

        var tonTai = await _db.GiangViens.AsNoTracking()
            .Where(g => ds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync(cancellationToken);
        var khongTonTai = ds.Except(tonTai).ToList();
        if (khongTonTai.Count > 0)
        {
            throw Loi422(
                $"Giảng viên không tồn tại: {string.Join(", ", khongTonTai)}.",
                "maCacGiangVien");
        }

        return ds;
    }

    public async Task<List<HoiDongResponse>> DanhSachAsync(
        string? maDot,
        CancellationToken cancellationToken = default)
    {
        var q = _db.HoiDongs.AsNoTracking()
            .Include(h => h.ThanhViens).ThenInclude(t => t.GiangVien).ThenInclude(g => g!.NguoiDung)
            .Include(h => h.SinhViens).ThenInclude(s => s.SinhVien).ThenInclude(s => s!.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(maDot))
            q = q.Where(h => h.MaDot == maDot);

        if (!LaDocTatCa)
        {
            if (!_currentUser.IsInRole(VaiTro.GiangVien))
                throw AppException.Forbidden("Bạn không có quyền xem danh sách hội đồng.");

            var maGv = await LayMaGiangVienCuaToiAsync(cancellationToken);
            q = maGv is null
                ? q.Where(_ => false)
                : q.Where(h => h.ThanhViens.Any(t => t.MaGiangVien == maGv));
        }

        var items = await q
            .OrderByDescending(h => h.NgayTao)
            .ToListAsync(cancellationToken);

        var maGvCuaToi = _currentUser.IsInRole(VaiTro.GiangVien)
            ? await LayMaGiangVienCuaToiAsync(cancellationToken)
            : null;

        var ketQua = new List<HoiDongResponse>(items.Count);
        foreach (var hd in items)
            ketQua.Add(await MapAsync(hd, maGvCuaToi, cancellationToken));
        return ketQua;
    }

    public async Task<List<GiangVienChonResponse>> DanhSachGiangVienChonAsync(
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var ds = await _db.GiangViens.AsNoTracking()
            .Include(g => g.NguoiDung)
            .Where(g => g.NguoiDung.TrangThai == TrangThaiNguoiDung.HoatDong)
            .OrderBy(g => g.NguoiDung.HoTen)
            .ToListAsync(cancellationToken);

        return ds.Select(g => new GiangVienChonResponse
        {
            MaGiangVien = g.Id,
            MaNguoiDung = g.MaNguoiDung,
            HoTen = g.NguoiDung.HoTen,
            Email = g.NguoiDung.Email
        }).ToList();
    }

    public async Task<HoiDongResponse> TaoAsync(TaoHoiDongRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var coDot = await _db.DotOjts.AnyAsync(d => d.Id == request.MaDot, cancellationToken);
        if (!coDot)
            throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var maCacGiangVien = await KiemTraCacGiangVienAsync(request.MaCacGiangVien, cancellationToken);

        var ten = request.TenHoiDong.Trim();
        var daCoTen = await _db.HoiDongs.AnyAsync(
            h => h.MaDot == request.MaDot && h.TenHoiDong == ten, cancellationToken);
        if (daCoTen)
            throw Loi422($"Đợt đã có hội đồng tên \"{ten}\".", "tenHoiDong");

        var hoiDong = new HoiDong
        {
            MaDot = request.MaDot,
            TenHoiDong = ten,
            Phong = string.IsNullOrWhiteSpace(request.Phong) ? null : request.Phong.Trim(),
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim()
        };
        _db.HoiDongs.Add(hoiDong);

        foreach (var maGv in maCacGiangVien)
        {
            _db.HoiDongThanhViens.Add(new HoiDongThanhVien
            {
                MaHoiDong = hoiDong.Id,
                MaGiangVien = maGv
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        await GhiAuditAsync(HanhDong.Them, hoiDong, "Tạo hội đồng chấm điểm", AuditMoi(hoiDong), cancellationToken);

        return await MapAsync(await LayHoiDongAsync(hoiDong.Id, cancellationToken), null, cancellationToken);
    }

    public async Task<HoiDongResponse> SuaAsync(
        string maHoiDong,
        SuaHoiDongRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var hoiDong = await LayHoiDongAsync(maHoiDong, cancellationToken, tracked: true);
        var maCacGiangVienMoi = await KiemTraCacGiangVienAsync(request.MaCacGiangVien, cancellationToken);

        var ten = request.TenHoiDong.Trim();
        var trungTen = await _db.HoiDongs.AnyAsync(
            h => h.Id != hoiDong.Id && h.MaDot == hoiDong.MaDot && h.TenHoiDong == ten, cancellationToken);
        if (trungTen)
            throw Loi422($"Đợt đã có hội đồng tên \"{ten}\".", "tenHoiDong");

        // GV bị gỡ mà đã nhập điểm trong hội đồng này → 409 (không mất điểm blind đã nhập).
        var cacSvCuaHd = hoiDong.SinhViens.Select(s => s.MaSinhVien).ToList();
        var cacBanCuaHdEntities = await _db.DiemTongKets
            .Where(b => b.MaDot == hoiDong.MaDot && cacSvCuaHd.Contains(b.MaSinhVien))
            .ToListAsync(cancellationToken);
        var cacBanCuaHd = cacBanCuaHdEntities.Select(b => b.Id).ToList();

        // An toàn nghiệp vụ: hội đồng có SV đã KHÓA điểm tổng kết thì không sửa thành viên —
        // tránh TinhLai tính lại xep_loai/diem_tong của bản ghi đã công bố qua đường sửa hội đồng.
        if (cacBanCuaHdEntities.Any(b => b.TrangThaiKhoa == TrangThaiKhoaDiem.DaKhoa))
        {
            throw AppException.Conflict(
                "Hội đồng có sinh viên đã khóa điểm tổng kết — không thể sửa thành viên hội đồng.");
        }
        var gvDaNhapTrongHd = await _db.DiemHoiDongs.AsNoTracking()
            .Where(d => cacBanCuaHd.Contains(d.MaDiemTongKet))
            .Select(d => d.MaGiangVien)
            .Distinct()
            .ToListAsync(cancellationToken);

        var thanhVienHienTai = await _db.HoiDongThanhViens.IgnoreQueryFilters()
            .Where(t => t.MaHoiDong == hoiDong.Id)
            .ToListAsync(cancellationToken);
        var theoGv = thanhVienHienTai.ToDictionary(t => t.MaGiangVien, StringComparer.Ordinal);

        foreach (var tv in thanhVienHienTai)
        {
            if (maCacGiangVienMoi.Contains(tv.MaGiangVien)) continue;
            if (gvDaNhapTrongHd.Contains(tv.MaGiangVien))
            {
                throw AppException.Conflict(
                    "Không gỡ được giảng viên đã nhập điểm trong hội đồng này.");
            }
        }

        var thanhPhanHoiDong = await _db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == hoiDong.MaDot && t.LoaiNguoiCham == LoaiNguoiChamDiem.HoiDong)
            .OrderBy(t => t.ThuTu)
            .FirstOrDefaultAsync(cancellationToken);

        var banTheoSv = cacBanCuaHdEntities.ToDictionary(b => b.MaSinhVien, StringComparer.Ordinal);

        IDbContextTransaction? tx = _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        try
        {
            hoiDong.TenHoiDong = ten;
            hoiDong.Phong = string.IsNullOrWhiteSpace(request.Phong) ? null : request.Phong.Trim();
            hoiDong.GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim();
            hoiDong.NgaySua = DateTime.UtcNow;

            foreach (var tv in thanhVienHienTai)
            {
                if (!maCacGiangVienMoi.Contains(tv.MaGiangVien))
                {
                    tv.DaXoa = true;
                    tv.NgaySua = DateTime.UtcNow;
                }
            }

            foreach (var maGv in maCacGiangVienMoi)
            {
                if (theoGv.TryGetValue(maGv, out var tvCu))
                {
                    tvCu.DaXoa = false;
                    tvCu.NgaySua = DateTime.UtcNow;
                }
                else
                {
                    _db.HoiDongThanhViens.Add(new HoiDongThanhVien
                    {
                        MaHoiDong = hoiDong.Id,
                        MaGiangVien = maGv
                    });
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            // Đồng bộ dòng TB hội đồng + điểm tổng cho MỖI SV thuộc hội đồng theo tập thành viên MỚI:
            // đủ người → upsert TB; chưa đủ (vd. vừa thêm GV) → xoá mềm TB cũ để diem_tong không còn chứa TB cũ.
            if (thanhPhanHoiDong is not null)
            {
                foreach (var maSv in cacSvCuaHd.Distinct())
                {
                    if (!banTheoSv.TryGetValue(maSv, out var ban)) continue;

                    var cacDiem = await _db.DiemHoiDongs.AsNoTracking()
                        .Where(d => d.MaDiemTongKet == ban.Id)
                        .Select(d => new { d.MaGiangVien, d.Diem })
                        .ToListAsync(cancellationToken);

                    var (daDu, trungBinh100) = HoiDongTinhDiemHelper.TinhTrungBinh(
                        maCacGiangVienMoi,
                        cacDiem.Select(d => (d.MaGiangVien, d.Diem)).ToList());

                    var dongTb = await _db.DiemThanhPhans.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(d => d.MaDiemTongKet == ban.Id
                                                   && d.MaThanhPhan == thanhPhanHoiDong.Id,
                            cancellationToken);

                    if (daDu)
                    {
                        var moiTao = dongTb is null;
                        dongTb ??= new DiemThanhPhan
                        {
                            MaDiemTongKet = ban.Id,
                            MaThanhPhan = thanhPhanHoiDong.Id
                        };
                        dongTb.Diem = trungBinh100!.Value;
                        dongTb.GhiChu = $"Hội đồng ({maCacGiangVienMoi.Count} thành viên)";
                        dongTb.MaNguoiNhap = null;
                        dongTb.DaXoa = false;
                        dongTb.NgaySua = moiTao ? null : DateTime.UtcNow;
                        if (moiTao) _db.DiemThanhPhans.Add(dongTb);
                    }
                    else if (dongTb is not null && !dongTb.DaXoa)
                    {
                        dongTb.DaXoa = true;
                        dongTb.NgaySua = DateTime.UtcNow;
                    }

                    await TinhLaiDiemHelper.TinhLaiVaGanAsync(_db, ban, cancellationToken);
                }

                await _db.SaveChangesAsync(cancellationToken);
            }

            await GhiAuditAsync(HanhDong.Sua, hoiDong, "Cập nhật hội đồng và thành viên", AuditMoi(hoiDong), cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            throw AppException.Conflict(
                "Dữ liệu hội đồng vừa thay đổi, vui lòng tải lại danh sách.");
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

        return await MapAsync(await LayHoiDongAsync(hoiDong.Id, cancellationToken), null, cancellationToken);
    }

    public async Task XoaAsync(string maHoiDong, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var hoiDong = await LayHoiDongAsync(maHoiDong, cancellationToken, tracked: true);

        var cacSvCuaHd = await _db.HoiDongSinhViens.AsNoTracking()
            .Where(s => s.MaHoiDong == hoiDong.Id)
            .Select(s => s.MaSinhVien)
            .ToListAsync(cancellationToken);
        var coDiem = await _db.DiemHoiDongs.AnyAsync(
            d => _db.DiemTongKets.Any(b => b.Id == d.MaDiemTongKet
                                           && b.MaDot == hoiDong.MaDot
                                           && cacSvCuaHd.Contains(b.MaSinhVien)),
            cancellationToken);
        if (coDiem)
            throw AppException.Conflict("Hội đồng đã có điểm nhập vào, không thể xoá.");

        hoiDong.DaXoa = true;
        hoiDong.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await GhiAuditAsync(HanhDong.Xoa, hoiDong, "Xoá mềm hội đồng", AuditMoi(hoiDong), cancellationToken);
    }

    public async Task<HoiDongResponse> GanSinhVienAsync(
        string maHoiDong,
        GanSinhVienHoiDongRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var hoiDong = await LayHoiDongAsync(maHoiDong, cancellationToken, tracked: true);

        var ds = (request.MaCacSinhVien ?? new List<string>())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (ds.Count == 0)
            throw Loi422("Danh sách sinh viên không được để trống.", "maCacSinhVien");

        var daDangKy = await _db.DangKyMons.AsNoTracking()
            .Where(d => d.MaDot == hoiDong.MaDot
                        && d.TrangThai == TrangThaiDangKyMon.DaDangKy
                        && ds.Contains(d.MaSinhVien))
            .Select(d => d.MaSinhVien)
            .ToListAsync(cancellationToken);
        var khongHopLe = ds.Except(daDangKy).ToList();
        if (khongHopLe.Count > 0)
        {
            var thongTin = await _db.SinhViens.AsNoTracking()
                .Where(s => khongHopLe.Contains(s.Id))
                .Select(s => s.MaSoSinhVien)
                .ToListAsync(cancellationToken);
            throw Loi422(
                $"Sinh viên chưa đăng ký học phần trong đợt: {(thongTin.Count > 0 ? string.Join(", ", thongTin) : string.Join(", ", khongHopLe))}.",
                "maCacSinhVien");
        }

        var daThuocHdKhac = await _db.HoiDongSinhViens.AsNoTracking()
            .Where(s => s.MaDot == hoiDong.MaDot
                        && s.MaHoiDong != hoiDong.Id
                        && ds.Contains(s.MaSinhVien))
            .ToListAsync(cancellationToken);
        if (daThuocHdKhac.Count > 0)
        {
            var thongTin = await _db.SinhViens.AsNoTracking()
                .Where(s => daThuocHdKhac.Select(x => x.MaSinhVien).Contains(s.Id))
                .Select(s => s.MaSoSinhVien)
                .ToListAsync(cancellationToken);
            throw Loi422(
                $"Sinh viên đã thuộc hội đồng khác cùng đợt: {string.Join(", ", thongTin)}.",
                "maCacSinhVien");
        }

        var hienCo = await _db.HoiDongSinhViens.IgnoreQueryFilters()
            .Where(s => s.MaDot == hoiDong.MaDot && ds.Contains(s.MaSinhVien))
            .ToListAsync(cancellationToken);
        var theoSv = hienCo.ToDictionary(s => s.MaSinhVien, StringComparer.Ordinal);

        foreach (var maSv in ds)
        {
            if (theoSv.TryGetValue(maSv, out var cu))
            {
                cu.MaHoiDong = hoiDong.Id;
                cu.DaXoa = false;
                cu.NgaySua = DateTime.UtcNow;
            }
            else
            {
                _db.HoiDongSinhViens.Add(new HoiDongSinhVien
                {
                    MaHoiDong = hoiDong.Id,
                    MaSinhVien = maSv,
                    MaDot = hoiDong.MaDot
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        await GhiAuditAsync(HanhDong.Sua, hoiDong, "Gán sinh viên vào hội đồng",
            new { hoiDong.MaDot, MaCacSinhVien = ds, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLy },
            cancellationToken);

        return await MapAsync(await LayHoiDongAsync(hoiDong.Id, cancellationToken), null, cancellationToken);
    }

    public async Task GoSinhVienAsync(
        string maHoiDong,
        string maSinhVien,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var hoiDong = await LayHoiDongAsync(maHoiDong, cancellationToken, tracked: false);

        var thanhVienSv = await _db.HoiDongSinhViens
            .FirstOrDefaultAsync(s => s.MaHoiDong == hoiDong.Id && s.MaSinhVien == maSinhVien, cancellationToken)
            ?? throw AppException.NotFound("Sinh viên không thuộc hội đồng này.");

        var coDiem = await _db.DiemHoiDongs.AnyAsync(
            d => _db.DiemTongKets.Any(b => b.Id == d.MaDiemTongKet
                                           && b.MaDot == hoiDong.MaDot
                                           && b.MaSinhVien == maSinhVien),
            cancellationToken);
        if (coDiem)
            throw AppException.Conflict("Sinh viên đã có điểm nhập trong hội đồng, không thể gỡ.");

        thanhVienSv.DaXoa = true;
        thanhVienSv.NgaySua = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await GhiAuditAsync(HanhDong.Sua, hoiDong, "Gỡ sinh viên khỏi hội đồng",
            new { MaSinhVien = maSinhVien, VaiTroChinh = _currentUser.VaiTro, VaiTroThaoTac = VaiTroQuanLy },
            cancellationToken);
    }

    private async Task<HoiDongResponse> MapAsync(
        HoiDong hd, string? maGvCuaToi, CancellationToken cancellationToken)
    {
        var ketQua = new HoiDongResponse
        {
            MaHoiDong = hd.Id,
            MaDot = hd.MaDot,
            TenHoiDong = hd.TenHoiDong,
            Phong = hd.Phong,
            GhiChu = hd.GhiChu,
            NgayTao = hd.NgayTao,
            TongThanhVien = hd.ThanhViens.Count
        };

        ketQua.DanhSachThanhVien = hd.ThanhViens
            .Select(t => new HoiDongThanhVienResponse
            {
                MaGiangVien = t.MaGiangVien,
                MaSoGiangVien = t.GiangVien?.MaSoGiangVien,
                HoTen = t.GiangVien?.NguoiDung.HoTen
            })
            .ToList();

        // Trạng thái nhập theo người xem + điểm TB khi đủ mọi thành viên (chỉ tính trên các SV của HĐ này).
        var cacBan = await _db.DiemTongKets.AsNoTracking()
            .Where(b => b.MaDot == hd.MaDot)
            .Select(b => new { b.Id, b.MaSinhVien })
            .ToListAsync(cancellationToken);
        var banTheoSv = cacBan.ToDictionary(b => b.MaSinhVien, b => b.Id, StringComparer.Ordinal);
        var maCacBan = cacBan.Select(b => b.Id).ToList();
        var cacDiem = maCacBan.Count == 0
            ? new List<DiemHoiDong>()
            : await _db.DiemHoiDongs.AsNoTracking()
                .Where(d => maCacBan.Contains(d.MaDiemTongKet))
                .ToListAsync(cancellationToken);
        var cacDiemTheoBan = cacDiem.GroupBy(d => d.MaDiemTongKet)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var cacMaGv = hd.ThanhViens.Select(t => t.MaGiangVien).ToHashSet(StringComparer.Ordinal);

        ketQua.DanhSachSinhVien = hd.SinhViens.Select(s =>
        {
            var item = new HoiDongSinhVienResponse
            {
                MaSinhVien = s.MaSinhVien,
                MaDiem = banTheoSv.TryGetValue(s.MaSinhVien, out var mb) ? mb : null,
                MaSoSinhVien = s.SinhVien?.MaSoSinhVien,
                HoTen = s.SinhVien?.NguoiDung.HoTen
            };

            if (banTheoSv.TryGetValue(s.MaSinhVien, out var maBan)
                && cacDiemTheoBan.TryGetValue(maBan, out var dsDiem))
            {
                if (maGvCuaToi is not null)
                    item.DaNhapCuaToi = dsDiem.Any(d => d.MaGiangVien == maGvCuaToi);

                var dsCuaThanhVien = dsDiem
                    .Where(d => cacMaGv.Contains(d.MaGiangVien))
                    .GroupBy(d => d.MaGiangVien)
                    .Select(g => g.First().Diem)
                    .ToList();
                if (cacMaGv.Count > 0 && dsCuaThanhVien.Count == cacMaGv.Count)
                {
                    item.DiemTrungBinh100 = Math.Round(
                        dsCuaThanhVien.Average() * 10m, 2, MidpointRounding.AwayFromZero);
                }
            }
            else if (maGvCuaToi is not null)
            {
                item.DaNhapCuaToi = false;
            }

            return item;
        }).ToList();

        ketQua.TongSinhVien = ketQua.DanhSachSinhVien.Count;
        return ketQua;
    }
}
