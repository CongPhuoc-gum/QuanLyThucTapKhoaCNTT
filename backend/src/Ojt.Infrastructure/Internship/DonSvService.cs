using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Notifications;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;
using Ojt.Infrastructure.Recruitment;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Đơn SV (Đợt 2B): sinh viên nộp đơn đổi chỗ/làm thêm DN thứ 2; Trưởng bộ môn/Trưởng khoa/Admin duyệt.
/// Duyệt đổi chỗ: phiên chính cũ (đang thực tập) → Rut + hạ xuống phụ, tạo hồ sơ + phiên CHÍNH mới ở DN đích.
/// Duyệt làm thêm (có tin đích): tạo hồ sơ TiepNhan + PHIÊN PHỤ ở DN đích, trừ slot.
/// </summary>
public class DonSvService : IDonSvService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;

    public DonSvService(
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

    // Duyệt/từ chối đơn: Trưởng bộ môn/Trưởng khoa (kể cả kiêm nhiệm qua CacVaiTro) hoặc Admin.
    private string? VaiTroDuyetDon => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin);

    private bool LaXemTatCa => _currentUser.CacVaiTro.Any(v =>
        v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin or VaiTro.GiaoVu);

    private void YeuCauQuyenDuyet()
    {
        if (VaiTroDuyetDon is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn, Trưởng khoa hoặc Admin được duyệt/từ chối đơn SV.");
    }

    private static AppException Loi422(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    private async Task<SinhVien> LaySinhVienCuaToiAsync(CancellationToken cancellationToken)
        => await _db.SinhViens
               .FirstOrDefaultAsync(s => s.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken)
           ?? throw AppException.NotFound("Không tìm thấy hồ sơ sinh viên của bạn.");

    private async Task<PhienOjt?> LayPhienChinhHienTaiAsync(
        string maSinhVien, string maDot, CancellationToken cancellationToken, bool tracked = false)
    {
        var q = tracked
            ? _db.PhienOjts.AsQueryable()
            : _db.PhienOjts.AsNoTracking().AsQueryable();
        return await q.FirstOrDefaultAsync(
            p => p.MaSinhVien == maSinhVien && p.MaDot == maDot && p.LaPhienChinh,
            cancellationToken);
    }

    private static (DateOnly? BatDau, DateOnly? KetThuc) NgayPhienFallback(PhienOjt? phienChinhCu, DotOjt dot)
        => (phienChinhCu?.NgayBatDau ?? dot.NgayBatDauThucTap ?? dot.NgayBatDau,
            phienChinhCu?.NgayKetThuc ?? dot.NgayKetThucThucTap ?? dot.NgayKetThuc);

    private async Task<IDbContextTransaction?> MoTransactionAsync(CancellationToken cancellationToken)
        => _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

    public async Task<DonSvResponse> TaoAsync(TaoDonSvRequest request, CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Chỉ sinh viên được tạo đơn.");

        var sinhVien = await LaySinhVienCuaToiAsync(cancellationToken);

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.MaDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

        var loaiDon = request.LoaiDon?.Trim() ?? string.Empty;
        if (!LoaiDonSv.HopLe(loaiDon))
            throw Loi422("Loại đơn phải là DoiCho hoặc LamThemDNThu2.", "loaiDon");

        if (string.IsNullOrWhiteSpace(request.LyDo))
            throw Loi422("Lý do không được để trống.", "lyDo");

        var maBaiDnMoi = string.IsNullOrWhiteSpace(request.MaBaiDnMoi) ? null : request.MaBaiDnMoi.Trim();
        var tenDnMoi = string.IsNullOrWhiteSpace(request.TenDnMoi) ? null : request.TenDnMoi.Trim();

        if (loaiDon == LoaiDonSv.DoiCho && maBaiDnMoi is null)
            throw Loi422("Đổi chỗ bắt buộc chọn tin đích để trừ chỉ tiêu.", "maBaiDnMoi");

        if (loaiDon == LoaiDonSv.LamThemDNThu2 && maBaiDnMoi is null && tenDnMoi is null)
            throw Loi422("Làm thêm DN thứ 2 cần chọn tin đích hoặc khai tên doanh nghiệp mới.", "maBaiDnMoi");

        if (maBaiDnMoi is not null)
        {
            var bai = await _db.BaiTuyenDungs.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == maBaiDnMoi, cancellationToken)
                ?? throw AppException.NotFound("Không tìm thấy tin tuyển dụng đích.");
            if (bai.MaDot != dot.Id)
                throw Loi422("Tin đích không thuộc đợt đã chọn.", "maBaiDnMoi");
        }

        var daCoDonChoDuyet = await _db.DonSvs.AnyAsync(
            d => d.MaSinhVien == sinhVien.Id
                 && d.MaDot == dot.Id
                 && d.LoaiDon == loaiDon
                 && d.TrangThai == TrangThaiDonSv.ChoDuyet,
            cancellationToken);
        if (daCoDonChoDuyet)
            throw AppException.Conflict("Bạn đã có đơn loại này đang chờ duyệt trong đợt.");

        var phienChinh = await LayPhienChinhHienTaiAsync(sinhVien.Id, dot.Id, cancellationToken);

        var don = new DonSv
        {
            MaSinhVien = sinhVien.Id,
            MaDot = dot.Id,
            LoaiDon = loaiDon,
            MaPhienHienTai = phienChinh?.Id,
            MaBaiDnMoi = maBaiDnMoi,
            TenDnMoi = tenDnMoi,
            LyDo = request.LyDo.Trim(),
            TrangThai = TrangThaiDonSv.ChoDuyet
        };

        _db.DonSvs.Add(don);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.DonSv, don.Id,
            moTa: $"Sinh viên nộp đơn {loaiDon}",
            giaTriMoi: new
            {
                don.MaSinhVien,
                don.MaDot,
                don.LoaiDon,
                don.MaBaiDnMoi,
                don.TenDnMoi,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return await ChiTietAsync(don.Id, cancellationToken);
    }

    public async Task<PagedResult<DonSvResponse>> DanhSachAsync(
        DonSvQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!LaXemTatCa && !_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Bạn không có quyền xem danh sách đơn SV.");

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.DonSvs.AsNoTracking()
            .Include(d => d.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(d => d.DotOjt)
            .Include(d => d.BaiDnMoi)
            .Include(d => d.NguoiDuyet)
            .AsQueryable();

        if (!LaXemTatCa)
        {
            var sinhVien = await LaySinhVienCuaToiAsync(cancellationToken);
            q = q.Where(d => d.MaSinhVien == sinhVien.Id);
        }

        if (!string.IsNullOrWhiteSpace(query.MaDot))
            q = q.Where(d => d.MaDot == query.MaDot);
        if (!string.IsNullOrWhiteSpace(query.LoaiDon))
            q = q.Where(d => d.LoaiDon == query.LoaiDon);
        if (!string.IsNullOrWhiteSpace(query.TrangThai))
            q = q.Where(d => d.TrangThai == query.TrangThai);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(d => d.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<DonSvResponse>
        {
            Items = items.Select(Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<DonSvResponse> ChiTietAsync(string maDon, CancellationToken cancellationToken = default)
    {
        if (!LaXemTatCa && !_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Bạn không có quyền xem đơn SV.");

        var don = await _db.DonSvs.AsNoTracking()
            .Include(d => d.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(d => d.DotOjt)
            .Include(d => d.BaiDnMoi)
            .Include(d => d.NguoiDuyet)
            .FirstOrDefaultAsync(d => d.Id == maDon, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đơn SV.");

        if (!LaXemTatCa)
        {
            var sinhVien = await LaySinhVienCuaToiAsync(cancellationToken);
            if (don.MaSinhVien != sinhVien.Id)
                throw AppException.NotFound("Không tìm thấy đơn SV.");
        }

        return Map(don);
    }

    public async Task<DonSvResponse> DuyetAsync(string maDon, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyet();

        var don = await _db.DonSvs
            .Include(d => d.SinhVien)
            .FirstOrDefaultAsync(d => d.Id == maDon, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đơn SV.");

        if (don.TrangThai != TrangThaiDonSv.ChoDuyet)
            throw AppException.Conflict("Đơn đã được xử lý.");

        var dot = await _db.DotOjts.AsNoTracking()
            .FirstAsync(d => d.Id == don.MaDot, cancellationToken);

        string? thongBaoKetQua = null;
        var now = DateTime.UtcNow;

        if (don.LoaiDon == LoaiDonSv.LamThemDNThu2 && string.IsNullOrWhiteSpace(don.MaBaiDnMoi))
        {
            // Chỉ khai tên DN (chưa có tin): không tự tạo doanh_nghiep/phiên từ text trần ở đợt này —
            // chỉ ghi nhận đã duyệt, bộ môn liên hệ tạo phiên khi DN sẵn sàng.
            don.TrangThai = TrangThaiDonSv.DaDuyet;
            don.MaNguoiDuyet = _currentUser.MaNguoiDung;
            don.NgayDuyet = now;
            don.NgaySua = now;
            await _db.SaveChangesAsync(cancellationToken);

            thongBaoKetQua = "Đơn đã được duyệt. Vui lòng liên hệ bộ môn để tạo phiên khi doanh nghiệp sẵn sàng.";

            await GhiAuditDuyetAsync(don, thongBaoKetQua, cancellationToken);
            await ThongBaoChoSinhVienAsync(don, "Đơn làm thêm DN thứ 2 đã được duyệt", thongBaoKetQua, cancellationToken);

            var kqText = Map(don);
            kqText.ThongBaoKetQua = thongBaoKetQua;
            return kqText;
        }

        var bai = await _db.BaiTuyenDungs
            .FirstOrDefaultAsync(b => b.Id == don.MaBaiDnMoi, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy tin tuyển dụng đích.");

        if (bai.SoLuongConLai <= 0)
            throw Loi422("Tin đích đã hết chỉ tiêu.", "maBaiDnMoi");

        var phienChinhCu = await LayPhienChinhHienTaiAsync(don.MaSinhVien, don.MaDot, cancellationToken, tracked: true);
        var maCvMoiNhat = await _db.HoSoCaNhans.AsNoTracking()
            .Where(c => c.MaSinhVien == don.MaSinhVien)
            .OrderByDescending(c => c.NgayTao)
            .Select(c => (string?)c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var tx = await MoTransactionAsync(cancellationToken);
        try
        {
            if (don.LoaiDon == LoaiDonSv.DoiCho)
            {
                // QUY TẮC HOÀN SLOT (sửa lỗi cũ A1) — gắn với SỰ KIỆN mất chỗ thật, hoàn đúng 1 lần:
                // - Slot bị tiêu thụ khi hồ sơ TiepNhan được tạo (bất kể sau đó có thành phiên hay không).
                // - Phiên chính đang DangThucTap bị Rut vì đổi chỗ: hoàn 1 slot cho tin của hồ sơ gắn với phiên
                //   (phien.MaHoSoUngTuyen) nếu có. Phiên tạo tay/import không gắn hồ sơ thì không hoàn (chưa từng trừ slot qua tin đó).
                // - Hồ sơ TiepNhan CHƯA thành phiên bị TuChoi: hoàn 1 slot cho tin của hồ sơ đó.
                // - Hồ sơ ĐÃ thành phiên chính bị Rut KHÔNG hoàn ở nhánh hồ sơ (đã loại trừ qua maCacPhien) —
                //   tránh hoàn trùng cùng 1 slot. Phiên ở trạng thái khác (DaHoanThanh/BaoLuu/Rut/Ngung sẵn) chỉ hạ cờ, không hoàn.
                var cacBaiDaKhoan = new Dictionary<string, BaiTuyenDung>(StringComparer.Ordinal);
                async Task<BaiTuyenDung?> LayBaiTrackedAsync(string maBai, CancellationToken ct)
                {
                    if (cacBaiDaKhoan.TryGetValue(maBai, out var baiTrackedCoSan))
                        return baiTrackedCoSan;
                    var baiTracked = await _db.BaiTuyenDungs.FirstOrDefaultAsync(b => b.Id == maBai, ct);
                    if (baiTracked is not null) cacBaiDaKhoan[maBai] = baiTracked;
                    return baiTracked;
                }

                // 1) Phiên chính cũ đang DangThucTap -> Rut + ghi lý do đổi chỗ; mọi phiên chính cũ đều hạ xuống phụ
                //    TRƯỚC (lưu riêng) để không vỡ partial unique khi tạo phiên chính mới.
                if (phienChinhCu is not null)
                {
                    if (phienChinhCu.TrangThai == TrangThaiPhienOjt.DangThucTap)
                    {
                        phienChinhCu.TrangThai = TrangThaiPhienOjt.Rut;
                        phienChinhCu.LyDoNghi = don.LyDo;
                        phienChinhCu.NgayNghi = DateOnly.FromDateTime(now);

                        if (!string.IsNullOrWhiteSpace(phienChinhCu.MaHoSoUngTuyen))
                        {
                            var maBaiCu = await _db.HoSoUngTuyens.AsNoTracking()
                                .Where(h => h.Id == phienChinhCu.MaHoSoUngTuyen)
                                .Select(h => h.MaBai)
                                .FirstOrDefaultAsync(cancellationToken);
                            if (!string.IsNullOrWhiteSpace(maBaiCu))
                            {
                                var baiCu = await LayBaiTrackedAsync(maBaiCu, cancellationToken);
                                if (baiCu is not null) SlotTiepNhanHelper.HoanMotSlot(baiCu);
                            }
                        }
                    }

                    phienChinhCu.LaPhienChinh = false;
                    phienChinhCu.NgaySua = now;
                    await _db.SaveChangesAsync(cancellationToken);
                }

                // 2) Hồ sơ TiepNhan chưa thành phiên của SV trong đợt -> TuChoi kèm lý do đổi chỗ (+ hoàn 1 slot/tin).
                //    Đây là đường duyệt bởi TBM nên bỏ qua chặn random-hủy của UngTuyenService (ghi nhận chủ đích).
                var maCacPhien = await _db.PhienOjts.AsNoTracking()
                    .Where(p => p.MaSinhVien == don.MaSinhVien && p.MaHoSoUngTuyen != null)
                    .Select(p => p.MaHoSoUngTuyen!)
                    .ToListAsync(cancellationToken);
                var cacHoSoCu = await _db.HoSoUngTuyens
                    .Where(h => h.MaSinhVien == don.MaSinhVien
                                && h.TrangThai == TrangThaiHoSoUngTuyen.TiepNhan
                                && _db.BaiTuyenDungs.Any(b => b.Id == h.MaBai && b.MaDot == don.MaDot)
                                && !maCacPhien.Contains(h.Id))
                    .ToListAsync(cancellationToken);
                foreach (var hoSoCu in cacHoSoCu)
                {
                    hoSoCu.TrangThai = TrangThaiHoSoUngTuyen.TuChoi;
                    hoSoCu.LyDoTuChoi = don.LyDo;
                    hoSoCu.NguoiQuyetDinh = _currentUser.MaNguoiDung;
                    hoSoCu.NgayQuyetDinh = now;
                    hoSoCu.NgaySua = now;

                    var baiCu = await LayBaiTrackedAsync(hoSoCu.MaBai, cancellationToken);
                    if (baiCu is not null) SlotTiepNhanHelper.HoanMotSlot(baiCu);
                }
            }

            // 3) Tạo hồ sơ TiepNhan ở DN đích + trừ slot/đóng tin.
            var hoSoMoi = new HoSoUngTuyen
            {
                MaSinhVien = don.MaSinhVien,
                MaBai = bai.Id,
                MaHoSoCaNhan = maCvMoiNhat,
                TrangThai = TrangThaiHoSoUngTuyen.TiepNhan,
                NgayNop = now,
                NguonTiepNhan = don.LoaiDon == LoaiDonSv.DoiCho
                    ? NguonTiepNhan.DonDoiCho
                    : NguonTiepNhan.DonLamThem,
                NguoiQuyetDinh = _currentUser.MaNguoiDung,
                NgayQuyetDinh = now
            };
            _db.HoSoUngTuyens.Add(hoSoMoi);
            SlotTiepNhanHelper.TruMotSlot(bai);

            // 4) Tạo phiên: đổi chỗ -> phiên CHÍNH mới; làm thêm -> phiên PHỤ.
            var (ngayBatDau, ngayKetThuc) = NgayPhienFallback(phienChinhCu, dot);
            _db.PhienOjts.Add(new PhienOjt
            {
                MaDot = don.MaDot,
                MaSinhVien = don.MaSinhVien,
                MaDoanhNghiep = bai.MaDoanhNghiep,
                MaNhanVien = null,
                MaGiangVien = phienChinhCu?.MaGiangVien,
                MaHoSoUngTuyen = hoSoMoi.Id,
                ViTriThucTap = bai.TenViTri,
                NgayBatDau = ngayBatDau,
                NgayKetThuc = ngayKetThuc,
                TrangThai = TrangThaiPhienOjt.DangThucTap,
                LaPhienChinh = don.LoaiDon == LoaiDonSv.DoiCho,
                MaDonSv = don.Id
            });

            don.TrangThai = TrangThaiDonSv.DaDuyet;
            don.MaNguoiDuyet = _currentUser.MaNguoiDung;
            don.NgayDuyet = now;
            don.NgaySua = now;

            await _db.SaveChangesAsync(cancellationToken);

            await GhiAuditDuyetAsync(don, null, cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            throw AppException.Conflict(
                "Phiên chính của sinh viên trong đợt vừa thay đổi, vui lòng tải lại danh sách.");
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

        await ThongBaoChoSinhVienAsync(don, "Đơn SV đã được duyệt",
            don.LoaiDon == LoaiDonSv.DoiCho
                ? "Đơn đổi chỗ đã được duyệt. Phiên thực tập mới tại doanh nghiệp đích đã được tạo."
                : "Đơn làm thêm doanh nghiệp thứ 2 đã được duyệt. Phiên phụ tại doanh nghiệp mới đã được tạo (không tính điểm).",
            cancellationToken);

        return await ChiTietAsync(don.Id, cancellationToken);
    }

    public async Task<DonSvResponse> TuChoiAsync(
        string maDon,
        TuChoiDonSvRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDuyet();

        var don = await _db.DonSvs
            .FirstOrDefaultAsync(d => d.Id == maDon, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đơn SV.");

        if (don.TrangThai != TrangThaiDonSv.ChoDuyet)
            throw AppException.Conflict("Đơn đã được xử lý.");

        if (string.IsNullOrWhiteSpace(request.LyDo))
            throw Loi422("Lý do từ chối không được để trống.", "lyDo");

        don.TrangThai = TrangThaiDonSv.DaTuChoi;
        don.MaNguoiDuyet = _currentUser.MaNguoiDung;
        don.NgayDuyet = DateTime.UtcNow;
        don.LyDoTuChoi = request.LyDo.Trim();
        don.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DonSv, don.Id,
            moTa: "Từ chối đơn SV",
            giaTriCu: new { TrangThai = TrangThaiDonSv.ChoDuyet },
            giaTriMoi: new
            {
                don.TrangThai,
                don.LyDoTuChoi,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroDuyetDon
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        await ThongBaoChoSinhVienAsync(don, "Đơn SV bị từ chối",
            $"Đơn của bạn đã bị từ chối. Lý do: {don.LyDoTuChoi}", cancellationToken);

        return await ChiTietAsync(don.Id, cancellationToken);
    }

    private async Task GhiAuditDuyetAsync(DonSv don, string? thongBaoKetQua, CancellationToken cancellationToken)
    {
        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.DonSv, don.Id,
            moTa: "Duyệt đơn SV",
            giaTriCu: new { TrangThai = TrangThaiDonSv.ChoDuyet },
            giaTriMoi: new
            {
                don.TrangThai,
                don.LoaiDon,
                don.MaPhienHienTai,
                don.MaBaiDnMoi,
                don.TenDnMoi,
                ThongBaoKetQua = thongBaoKetQua,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroDuyetDon
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private async Task ThongBaoChoSinhVienAsync(
        DonSv don, string tieuDe, string noiDung, CancellationToken cancellationToken)
    {
        var maNguoiDung = await _db.SinhViens.AsNoTracking()
            .Where(s => s.Id == don.MaSinhVien)
            .Select(s => s.MaNguoiDung)
            .FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(maNguoiDung)) return;

        try
        {
            await _notifier.GuiAsync(
                maNguoiDung,
                LoaiSuKienThongBao.HeThong,
                tieuDe,
                noiDung,
                $"/don-sv/{don.Id}",
                guiMail: false,
                cancellationToken);
        }
        catch
        {
            // Lỗi thông báo không hỏng nghiệp vụ đã lưu.
        }
    }

    private static DonSvResponse Map(DonSv d) => new()
    {
        MaDon = d.Id,
        MaSinhVien = d.MaSinhVien,
        MaSoSinhVien = d.SinhVien?.MaSoSinhVien,
        HoTenSinhVien = d.SinhVien?.NguoiDung.HoTen,
        MaDot = d.MaDot,
        TenDot = d.DotOjt?.TenDot,
        LoaiDon = d.LoaiDon,
        MaPhienHienTai = d.MaPhienHienTai,
        MaBaiDnMoi = d.MaBaiDnMoi,
        TenViTriDnMoi = d.BaiDnMoi?.TenViTri,
        TenDnMoi = d.TenDnMoi,
        LyDo = d.LyDo,
        TrangThai = d.TrangThai,
        MaNguoiDuyet = d.MaNguoiDuyet,
        HoTenNguoiDuyet = d.NguoiDuyet?.HoTen,
        NgayDuyet = d.NgayDuyet,
        LyDoTuChoi = d.LyDoTuChoi,
        NgayTao = d.NgayTao
    };
}
