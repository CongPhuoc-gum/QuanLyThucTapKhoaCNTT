using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>
/// Phân công đợt (Đợt 2B): nhóm SV đã có việc/đang xử lý/chưa có việc, random chốt danh sách
/// (preview không ghi DB, confirm revalidate trong transaction), xin DN mở thêm slot, random GVHD cân bằng.
/// </summary>
public class PhanCongService : IPhanCongService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;
    private readonly IThongBaoNotifier _notifier;

    public PhanCongService(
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

    // Đọc phân công: Trưởng bộ môn/Trưởng khoa/Admin/Giáo vụ (gồm kiêm nhiệm qua CacVaiTro).
    private bool LaDocPhanCong => _currentUser.CacVaiTro.Any(v =>
        v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin or VaiTro.GiaoVu);

    // Ghi phân công: Trưởng bộ môn/Admin (gồm kiêm nhiệm qua CacVaiTro).
    private string? VaiTroGhiPhanCong => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.TrungBoMon or VaiTro.Admin);

    private void YeuCauQuyenDoc()
    {
        if (!LaDocPhanCong)
            throw AppException.Forbidden("Bạn không có quyền xem phân công của đợt.");
    }

    private void YeuCauQuyenGhi()
    {
        if (VaiTroGhiPhanCong is null)
            throw AppException.Forbidden("Chỉ Trưởng bộ môn hoặc Admin được chốt phân công.");
    }

    private async Task<DotOjt> LayDotAsync(string maDot, CancellationToken cancellationToken)
        => await _db.DotOjts.AsNoTracking()
               .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
           ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");

    private static void XaoTron<T>(List<T> danhSach)
    {
        for (var i = danhSach.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (danhSach[i], danhSach[j]) = (danhSach[j], danhSach[i]);
        }
    }

    private async Task<IDbContextTransaction?> MoTransactionAsync(CancellationToken cancellationToken)
        => _db.Database.IsRelational()
            ? await _db.Database.BeginTransactionAsync(cancellationToken)
            : null;

    // -------------------------------------------------------------------
    // Nhóm sinh viên theo trạng thái "đã có việc"
    // -------------------------------------------------------------------
    private sealed record NhomSinhVien(
        List<PhanCongSinhVienItem> DaCoViec,
        List<PhanCongSinhVienItem> DangXuLy,
        List<PhanCongSinhVienItem> ChuaCoViec,
        Dictionary<string, PhanCongSinhVienItem> TheoMaSinhVien);

    private async Task<NhomSinhVien> LayNhomSinhVienAsync(string maDot, CancellationToken cancellationToken)
    {
        var maCacSv = await _db.DangKyMons.AsNoTracking()
            .Where(d => d.MaDot == maDot && d.TrangThai == TrangThaiDangKyMon.DaDangKy)
            .Select(d => d.MaSinhVien)
            .Distinct()
            .ToListAsync(cancellationToken);

        var hoSos = await _db.SinhViens.AsNoTracking()
            .Include(s => s.NguoiDung)
            .Where(s => maCacSv.Contains(s.Id))
            .ToListAsync(cancellationToken);

        // Đã có việc: phiên CHÍNH chưa Rut/Ngung, HOẶC hồ sơ TiepNhan (bài tuyển dùng chung mọi đợt), HOẶC tờ trình DN ngoài đã duyệt.
        var coPhienChinh = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == maDot && p.LaPhienChinh
                        && p.TrangThai != TrangThaiPhienOjt.Rut
                        && p.TrangThai != TrangThaiPhienOjt.Ngung)
            .Select(p => p.MaSinhVien)
            .ToListAsync(cancellationToken);

        var coHoSoTiepNhan = await _db.HoSoUngTuyens.AsNoTracking()
            .Where(h => h.TrangThai == TrangThaiHoSoUngTuyen.TiepNhan)
            .Select(h => h.MaSinhVien)
            .ToListAsync(cancellationToken);

        var coToTrinhDaDuyet = await _db.ToTrinhDoanhNghiepNgoais.AsNoTracking()
            .Where(t => t.MaDot == maDot && t.TrangThaiDuyet == TrangThaiDuyetToTrinh.DaDuyet)
            .Select(t => t.MaSinhVien)
            .ToListAsync(cancellationToken);

        var dangXuLySet = new HashSet<string>(await _db.HoSoUngTuyens.AsNoTracking()
            .Where(h => h.TrangThai == TrangThaiHoSoUngTuyen.ChoDuyet
                         || h.TrangThai == TrangThaiHoSoUngTuyen.MoiPV)
            .Select(h => h.MaSinhVien)
            .ToListAsync(cancellationToken));

        var daCoViecSet = new HashSet<string>(coPhienChinh.Concat(coHoSoTiepNhan).Concat(coToTrinhDaDuyet));

        var tatCa = new List<PhanCongSinhVienItem>();
        var theoMa = new Dictionary<string, PhanCongSinhVienItem>(StringComparer.Ordinal);
        foreach (var sv in hoSos)
        {
            var nhom = daCoViecSet.Contains(sv.Id)
                ? "DaCoViec"
                : dangXuLySet.Contains(sv.Id) ? "DangXuLy" : "ChuaCoViec";
            var item = new PhanCongSinhVienItem
            {
                MaSinhVien = sv.Id,
                MaSoSinhVien = sv.MaSoSinhVien,
                HoTen = sv.NguoiDung?.HoTen ?? string.Empty,
                Lop = sv.Lop,
                Email = sv.NguoiDung?.Email,
                Nhom = nhom
            };
            tatCa.Add(item);
            theoMa[sv.Id] = item;
        }

        List<PhanCongSinhVienItem> SapXep(List<PhanCongSinhVienItem> ds)
            => ds.OrderBy(x => x.HoTen).ThenBy(x => x.MaSoSinhVien).ToList();

        return new NhomSinhVien(
            SapXep(tatCa.Where(x => x.Nhom == "DaCoViec").ToList()),
            SapXep(tatCa.Where(x => x.Nhom == "DangXuLy").ToList()),
            SapXep(tatCa.Where(x => x.Nhom == "ChuaCoViec").ToList()),
            theoMa);
    }

    public async Task<PhanCongSinhVienResponse> SinhVienCuaDotAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDoc();
        await LayDotAsync(maDot, cancellationToken);

        var nhom = await LayNhomSinhVienAsync(maDot, cancellationToken);
        return new PhanCongSinhVienResponse
        {
            DaCoViec = nhom.DaCoViec,
            DangXuLy = nhom.DangXuLy,
            ChuaCoViec = nhom.ChuaCoViec
        };
    }

    // -------------------------------------------------------------------
    // Tin đủ điều kiện random
    // -------------------------------------------------------------------
    private static bool DuDieuKienRandom(BaiTuyenDung bai)
        => bai.TrangThaiTuyen == TrangThaiTuyen.DangTuyen
           && !bai.CanPhongVan
           && bai.SoLuongConLai > 0
           && bai.DoanhNghiep?.TrangThai == TrangThaiDoanhNghiep.DangHopTac;

    private static string LyDoKhongDuDieuKien(BaiTuyenDung bai)
    {
        if (bai.CanPhongVan) return "Tin có phỏng vấn.";
        if (bai.SoLuongConLai <= 0) return "Tin đã hết chỉ tiêu.";
        if (bai.DoanhNghiep?.TrangThai != TrangThaiDoanhNghiep.DangHopTac) return "Doanh nghiệp đã ngừng hợp tác.";
        if (bai.TrangThaiTuyen != TrangThaiTuyen.DangTuyen) return "Tin đã đóng tuyển.";
        return "Không đủ điều kiện.";
    }

    private static TinRandomItem MapTin(BaiTuyenDung bai) => new()
    {
        MaBai = bai.Id,
        TenViTri = bai.TenViTri,
        TenDoanhNghiep = bai.DoanhNghiep?.TenDoanhNghiep ?? string.Empty,
        MaDoanhNghiep = bai.MaDoanhNghiep,
        SoLuongConLai = bai.SoLuongConLai,
        CanPhongVan = bai.CanPhongVan,
        TenDot = bai.DotOjt?.TenDot ?? bai.MaDot
    };

    public async Task<TinRandomResponse> TinRandomAsync(string maDot, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDoc();
        await LayDotAsync(maDot, cancellationToken);

        // Bài tuyển dụng dùng chung cho mọi đợt (maDot chỉ là đợt phát hành).
        var cacBai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DoanhNghiep)
            .Include(b => b.DotOjt)
            .ToListAsync(cancellationToken);

        return new TinRandomResponse
        {
            DuDieuKien = cacBai.Where(DuDieuKienRandom).Select(MapTin).ToList(),
            DaHetSlotKhongPV = cacBai
                .Where(b => !b.CanPhongVan && b.SoLuongConLai <= 0
                            && b.TrangThaiTuyen != TrangThaiTuyen.DaKhoa)
                .Select(MapTin)
                .ToList()
        };
    }

    // -------------------------------------------------------------------
    // Random chốt danh sách: preview (không ghi DB) + confirm (1 transaction)
    // -------------------------------------------------------------------
    public async Task<RandomPreviewResponse> RandomPreviewAsync(
        string maDot,
        RandomPreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGhi();
        await LayDotAsync(maDot, cancellationToken);

        // Bài tuyển dụng dùng chung cho mọi đợt (maDot chỉ là đợt phát hành).
        var cacBai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DoanhNghiep)
            .Include(b => b.DotOjt)
            .ToListAsync(cancellationToken);
        var baiTheoId = cacBai.ToDictionary(b => b.Id, StringComparer.Ordinal);

        var boQua = new List<RandomBoQuaItem>();
        List<BaiTuyenDung> cacBaiDuDieuKien;

        if (request.MaCacBai is { Count: > 0 })
        {
            cacBaiDuDieuKien = new List<BaiTuyenDung>();
            foreach (var maBai in request.MaCacBai.Distinct(StringComparer.Ordinal))
            {
                if (!baiTheoId.TryGetValue(maBai, out var bai))
                {
                    boQua.Add(new RandomBoQuaItem { MaBai = maBai, LyDo = "Tin tuyển dụng không tồn tại." });
                }
                else if (!DuDieuKienRandom(bai))
                {
                    boQua.Add(new RandomBoQuaItem { MaBai = maBai, LyDo = LyDoKhongDuDieuKien(bai) });
                }
                else
                {
                    cacBaiDuDieuKien.Add(bai);
                }
            }
        }
        else
        {
            cacBaiDuDieuKien = cacBai.Where(DuDieuKienRandom).ToList();
        }

        var nhom = await LayNhomSinhVienAsync(maDot, cancellationToken);
        var dsSv = nhom.ChuaCoViec.ToList();
        XaoTron(dsSv);

        var slots = new List<BaiTuyenDung>();
        foreach (var bai in cacBaiDuDieuKien)
            for (var i = 0; i < bai.SoLuongConLai; i++)
                slots.Add(bai);
        XaoTron(slots);

        var assignments = new List<RandomAssignmentItem>();
        var soCap = Math.Min(dsSv.Count, slots.Count);
        for (var i = 0; i < soCap; i++)
        {
            assignments.Add(new RandomAssignmentItem
            {
                MaSinhVien = dsSv[i].MaSinhVien,
                MaSoSinhVien = dsSv[i].MaSoSinhVien,
                HoTen = dsSv[i].HoTen,
                MaBai = slots[i].Id,
                TenViTri = slots[i].TenViTri,
                TenDn = slots[i].DoanhNghiep?.TenDoanhNghiep ?? string.Empty
            });
        }

        var chuaPhanDuoc = dsSv.Skip(soCap)
            .Select(sv => new RandomChuaPhanDuocItem { MaSinhVien = sv.MaSinhVien, HoTen = sv.HoTen })
            .ToList();

        return new RandomPreviewResponse
        {
            Assignments = assignments,
            ChuaPhanDuoc = chuaPhanDuoc,
            BoQua = boQua
        };
    }

    public async Task<RandomConfirmResponse> RandomConfirmAsync(
        string maDot,
        RandomConfirmRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGhi();
        await LayDotAsync(maDot, cancellationToken);

        if (request.Assignments is null || request.Assignments.Count == 0)
            throw Loi422("Danh sách phân công không được để trống.", "assignments");

        var ketQua = new RandomConfirmResponse();
        var now = DateTime.UtcNow;

        var tx = await MoTransactionAsync(cancellationToken);
        var thongBaoSv = new List<string>();
        var thongBaoHrTheoBai = new Dictionary<string, int>(StringComparer.Ordinal);
        var tenViTriTheoBai = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var nhom = await LayNhomSinhVienAsync(maDot, cancellationToken);
            var chuaCoViec = new HashSet<string>(
                nhom.ChuaCoViec.Select(s => s.MaSinhVien), StringComparer.Ordinal);

            // Khóa dòng các tin liên quan theo thứ tự id TĂNG DẦN trong transaction (FOR UPDATE,
            // cùng pattern KhoaBaiTuyenDungAsync của UngTuyenService) trước khi revalidate/trừ slot —
            // hai lần confirm đồng thời lấy khóa theo cùng thứ tự nên không deadlock và không vượt slot.
            var maCacBai = request.Assignments.Select(a => a.MaBai)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();
            var baiTheoId = new Dictionary<string, BaiTuyenDung>(StringComparer.Ordinal);
            foreach (var maBai in maCacBai)
            {
                BaiTuyenDung? bai;
                if (_db.Database.IsRelational())
                {
                    bai = await _db.BaiTuyenDungs
                        .FromSqlInterpolated<BaiTuyenDung>(
                            $"SELECT * FROM bai_tuyen_dung WHERE ma_bai = {maBai} AND da_xoa = FALSE FOR UPDATE")
                        .Include(b => b.DoanhNghiep)
                        .FirstOrDefaultAsync(cancellationToken);
                }
                else
                {
                    bai = await _db.BaiTuyenDungs
                        .Include(b => b.DoanhNghiep)
                        .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken);
                }

                if (bai is not null)
                {
                    baiTheoId[maBai] = bai;
                    tenViTriTheoBai[maBai] = bai.TenViTri;
                }
            }

            // CV mới nhất của từng SV liên quan.
            var maCacSv = request.Assignments.Select(a => a.MaSinhVien).Distinct().ToList();
            var cvMoiNhatTheoSv = new Dictionary<string, string>(StringComparer.Ordinal);
            var cacCv = await _db.HoSoCaNhans.AsNoTracking()
                .Where(c => maCacSv.Contains(c.MaSinhVien))
                .OrderByDescending(c => c.NgayTao)
                .ToListAsync(cancellationToken);
            foreach (var cv in cacCv)
            {
                if (!cvMoiNhatTheoSv.ContainsKey(cv.MaSinhVien))
                    cvMoiNhatTheoSv[cv.MaSinhVien] = cv.Id;
            }

            var svDaGanTrongLuot = new HashSet<string>(StringComparer.Ordinal);
            foreach (var cap in request.Assignments)
            {
                string? loi = null;

                if (!chuaCoViec.Contains(cap.MaSinhVien) || svDaGanTrongLuot.Contains(cap.MaSinhVien))
                    loi = "Sinh viên đã có việc hoặc không thuộc nhóm chưa có việc.";

                BaiTuyenDung? bai = null;
                if (loi is null)
                {
                    if (!baiTheoId.TryGetValue(cap.MaBai, out bai))
                        loi = "Tin tuyển dụng không tồn tại.";
                    else if (bai.CanPhongVan)
                        loi = "Tin có phỏng vấn — không thuộc diện random.";
                    else if (bai.DoanhNghiep?.TrangThai != TrangThaiDoanhNghiep.DangHopTac)
                        loi = "Doanh nghiệp đã ngừng hợp tác.";
                    else if (bai.TrangThaiTuyen != TrangThaiTuyen.DangTuyen)
                        loi = "Tin đã đóng tuyển.";
                    else if (bai.SoLuongConLai <= 0)
                        loi = "Tin đã hết chỉ tiêu.";
                }

                if (loi is null && bai is not null)
                {
                    var daCoHoSo = await _db.HoSoUngTuyens.IgnoreQueryFilters()
                        .AnyAsync(h => h.MaSinhVien == cap.MaSinhVien && h.MaBai == cap.MaBai, cancellationToken);
                    if (daCoHoSo)
                        loi = "Sinh viên đã có hồ sơ cho tin này.";
                }

                string? maCvMoiNhat = null;
                if (loi is null)
                {
                    if (!cvMoiNhatTheoSv.TryGetValue(cap.MaSinhVien, out var maCv))
                        loi = "Sinh viên chưa có CV.";
                    else
                        maCvMoiNhat = maCv;
                }

                if (loi is not null || bai is null)
                {
                    ketQua.ThatBai.Add(new RandomThatBaiItem
                    {
                        MaSinhVien = cap.MaSinhVien,
                        MaBai = cap.MaBai,
                        LyDo = loi ?? "Không hợp lệ."
                    });
                    continue;
                }

                _db.HoSoUngTuyens.Add(new HoSoUngTuyen
                {
                    MaSinhVien = cap.MaSinhVien,
                    MaBai = bai.Id,
                    MaHoSoCaNhan = maCvMoiNhat,
                    TrangThai = TrangThaiHoSoUngTuyen.TiepNhan,
                    NgayNop = now,
                    NguonTiepNhan = NguonTiepNhan.RandomChotDanhSach,
                    NguoiQuyetDinh = _currentUser.MaNguoiDung,
                    NgayQuyetDinh = now
                });
                SlotTiepNhanHelper.TruMotSlot(bai);
                svDaGanTrongLuot.Add(cap.MaSinhVien);
                ketQua.DaTao++;

                var itemSv = nhom.TheoMaSinhVien.GetValueOrDefault(cap.MaSinhVien);
                var maNguoiDungSv = await _db.SinhViens.AsNoTracking()
                    .Where(s => s.Id == cap.MaSinhVien)
                    .Select(s => s.MaNguoiDung)
                    .FirstOrDefaultAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(maNguoiDungSv))
                    thongBaoSv.Add(maNguoiDungSv);
                _ = itemSv;
                thongBaoHrTheoBai[bai.Id] = thongBaoHrTheoBai.GetValueOrDefault(bai.Id) + 1;
            }

            await _db.SaveChangesAsync(cancellationToken);

            await _audit.GhiAsync(
                HanhDong.Them, TenBang.HoSoUngTuyen, maDot,
                moTa: $"Random chốt danh sách đợt: tạo {ketQua.DaTao} hồ sơ tiếp nhận bắt buộc",
                giaTriMoi: new
                {
                    MaDot = maDot,
                    ketQua.DaTao,
                    SoThatBai = ketQua.ThatBai.Count,
                    VaiTroChinh = _currentUser.VaiTro,
                    VaiTroThaoTac = VaiTroGhiPhanCong
                },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            throw AppException.Conflict(
                "Dữ liệu phân công vừa thay đổi (có thể có request chốt danh sách đồng thời), vui lòng xem trước lại.");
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

        // Thông báo sau khi commit (lỗi thông báo không hỏng nghiệp vụ đã lưu).
        foreach (var maNguoiDungSv in thongBaoSv.Distinct())
        {
            try
            {
                await _notifier.GuiAsync(
                    maNguoiDungSv,
                    LoaiSuKienThongBao.HeThong,
                    "Được phân công thực tập theo chốt danh sách",
                    "Bạn đã được phân công thực tập bắt buộc theo chốt danh sách của đợt. "
                    + "Muốn đổi chỗ, vui lòng nộp đơn đổi chỗ để Trưởng bộ môn xem xét.",
                    "/dang-ky-cua-toi",
                    guiMail: false,
                    cancellationToken);
            }
            catch
            {
                // Bỏ qua lỗi gửi thông báo của từng SV.
            }
        }

        foreach (var (maBai, soLuong) in thongBaoHrTheoBai)
        {
            var nguoiNhan = await LayNguoiDungHrCuaBaiAsync(maBai, cancellationToken);
            if (nguoiNhan.Count == 0) continue;
            try
            {
                await _notifier.GuiNhieuAsync(
                    nguoiNhan,
                    LoaiSuKienThongBao.HeThong,
                    "Doanh nghiệp được phân công thêm sinh viên thực tập",
                    $"Bộ môn đã phân công {soLuong} sinh viên thực tập vào vị trí {tenViTriTheoBai.GetValueOrDefault(maBai, "thực tập")} theo chốt danh sách. "
                    + "Vui lòng chuẩn bị mentor và xác nhận tiếp nhận trên hệ thống.",
                    $"/bai-tuyen-dung/{maBai}",
                    guiMail: true,
                    cancellationToken);
            }
            catch
            {
                // Bỏ qua lỗi gửi thông báo tới DN.
            }
        }

        return ketQua;
    }

    /// <summary>Người nhận thông báo của DN cho một tin: HR phụ trách tin, thiếu thì mọi HR/CaHai của DN.</summary>
    private async Task<List<string>> LayNguoiDungHrCuaBaiAsync(string maBai, CancellationToken cancellationToken)
    {
        var bai = await _db.BaiTuyenDungs.AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken);
        if (bai is null) return new List<string>();

        if (!string.IsNullOrWhiteSpace(bai.MaHrPhuTrach))
        {
            var maNguoiDungHr = await _db.NhanVienDns.AsNoTracking()
                .Where(n => n.Id == bai.MaHrPhuTrach && n.MaNguoiDung != null)
                .Select(n => n.MaNguoiDung)
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(maNguoiDungHr)) return new List<string> { maNguoiDungHr };
        }

        return await _db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaDoanhNghiep == bai.MaDoanhNghiep
                        && n.MaNguoiDung != null
                        && (n.VaiTroNoiBo == VaiTroNoiBo.Hr || n.VaiTroNoiBo == VaiTroNoiBo.CaHai))
            .Select(n => n.MaNguoiDung!)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private static AppException Loi422(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    // -------------------------------------------------------------------
    // Xin DN mở thêm chỉ tiêu
    // -------------------------------------------------------------------
    public async Task<YeuCauThemSlotResponse> GuiYeuCauThemSlotAsync(
        string maBai,
        TaoYeuCauThemSlotRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGhi();

        if (request.SoLuongCanThem <= 0)
            throw Loi422("Số lượng cần thêm phải lớn hơn 0.", "soLuongCanThem");

        var bai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DoanhNghiep)
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        var daCoChuaTraLoi = await _db.YeuCauThemSlots.AnyAsync(
            y => y.MaBai == maBai && y.TrangThai == TrangThaiYeuCauThemSlot.ChoPhanHoi,
            cancellationToken);
        if (daCoChuaTraLoi)
            throw AppException.Conflict("Bài này đang có yêu cầu mở thêm chỉ tiêu chờ DN phản hồi.");

        var yeuCau = new YeuCauThemSlot
        {
            MaBai = bai.Id,
            MaDot = bai.MaDot,
            MaNguoiGui = _currentUser.MaNguoiDung ?? string.Empty,
            SoLuongCanThem = request.SoLuongCanThem,
            GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim(),
            TrangThai = TrangThaiYeuCauThemSlot.ChoPhanHoi
        };

        _db.YeuCauThemSlots.Add(yeuCau);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.YeuCauThemSlot, yeuCau.Id,
            moTa: $"Xin DN mở thêm {yeuCau.SoLuongCanThem} chỉ tiêu cho vị trí {bai.TenViTri}",
            giaTriMoi: new
            {
                yeuCau.MaBai,
                yeuCau.MaDot,
                yeuCau.SoLuongCanThem,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroGhiPhanCong
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        var nguoiNhan = await LayNguoiDungHrCuaBaiAsync(bai.Id, cancellationToken);
        if (nguoiNhan.Count > 0)
        {
            try
            {
                await _notifier.GuiNhieuAsync(
                    nguoiNhan,
                    LoaiSuKienThongBao.HeThong,
                    "Bộ môn xin mở thêm chỉ tiêu tuyển dụng",
                    $"Bộ môn đề nghị công ty {bai.DoanhNghiep?.TenDoanhNghiep} mở thêm {yeuCau.SoLuongCanThem} chỉ tiêu "
                    + $"cho vị trí {bai.TenViTri} để phân công sinh viên thực tập. Vui lòng phản hồi trên hệ thống.",
                    $"/bai-tuyen-dung/{bai.Id}",
                    guiMail: true,
                    cancellationToken);
            }
            catch
            {
                // Lỗi thông báo không hỏng nghiệp vụ đã lưu.
            }
        }

        return MapYeuCau(yeuCau, bai.TenViTri, bai.DoanhNghiep?.TenDoanhNghiep);
    }

    public async Task<YeuCauThemSlotResponse> PhanHoiYeuCauAsync(
        string maBai,
        string maYeuCau,
        PhanHoiYeuCauRequest request,
        CancellationToken cancellationToken = default)
    {
        var bai = await _db.BaiTuyenDungs.AsNoTracking()
            .Include(b => b.DoanhNghiep)
            .FirstOrDefaultAsync(b => b.Id == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        // Chỉ HR/CaHai của đúng DN của tin: DN khác/không gắn DN → 404; Mentor thuần → 403.
        var nhanVienCuaToi = await _db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(n => n.MaNguoiDung == _currentUser.MaNguoiDung, cancellationToken);
        if (nhanVienCuaToi is null || nhanVienCuaToi.MaDoanhNghiep != bai.MaDoanhNghiep)
            throw AppException.NotFound("Không tìm thấy bài tuyển dụng.");

        if (!VaiTroNoiBo.LaHr(nhanVienCuaToi.VaiTroNoiBo))
            throw AppException.Forbidden("Chỉ HR của doanh nghiệp được phản hồi yêu cầu mở thêm chỉ tiêu.");

        var yeuCau = await _db.YeuCauThemSlots
            .FirstOrDefaultAsync(y => y.Id == maYeuCau && y.MaBai == maBai, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy yêu cầu mở thêm chỉ tiêu.");

        if (yeuCau.TrangThai != TrangThaiYeuCauThemSlot.ChoPhanHoi)
            throw AppException.Conflict("Yêu cầu này đã được phản hồi.");

        var now = DateTime.UtcNow;
        if (request.ChapNhan)
        {
            if (!request.SoLuongThem.HasValue || request.SoLuongThem.Value <= 0)
                throw Loi422("Số lượng mở thêm thực tế phải lớn hơn 0.", "soLuongThem");

            var baiTracked = await _db.BaiTuyenDungs
                .FirstAsync(b => b.Id == maBai, cancellationToken);
            baiTracked.SoLuong += request.SoLuongThem.Value;
            baiTracked.SoLuongConLai += request.SoLuongThem.Value;
            baiTracked.PhienBan += 1;
            baiTracked.NgaySua = now;
            if (baiTracked.TrangThaiTuyen == TrangThaiTuyen.DaDong)
                baiTracked.TrangThaiTuyen = TrangThaiTuyen.DangTuyen;

            yeuCau.TrangThai = TrangThaiYeuCauThemSlot.DaChapNhan;
            yeuCau.SoLuongThemThucTe = request.SoLuongThem.Value;
            yeuCau.LyDoTuChoi = null;
        }
        else
        {
            if (string.IsNullOrWhiteSpace(request.LyDo))
                throw Loi422("Lý do từ chối không được để trống.", "lyDo");

            yeuCau.TrangThai = TrangThaiYeuCauThemSlot.DaTuChoi;
            yeuCau.LyDoTuChoi = request.LyDo.Trim();
        }

        yeuCau.MaNguoiPhanHoi = _currentUser.MaNguoiDung;
        yeuCau.NgayPhanHoi = now;
        yeuCau.NgaySua = now;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.YeuCauThemSlot, yeuCau.Id,
            moTa: request.ChapNhan ? "DN chấp nhận mở thêm chỉ tiêu" : "DN từ chối mở thêm chỉ tiêu",
            giaTriMoi: new
            {
                yeuCau.TrangThai,
                yeuCau.SoLuongThemThucTe,
                yeuCau.LyDoTuChoi,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        if (!string.IsNullOrWhiteSpace(yeuCau.MaNguoiGui))
        {
            try
            {
                await _notifier.GuiAsync(
                    yeuCau.MaNguoiGui,
                    LoaiSuKienThongBao.HeThong,
                    request.ChapNhan ? "Doanh nghiệp đã mở thêm chỉ tiêu" : "Doanh nghiệp từ chối mở thêm chỉ tiêu",
                    request.ChapNhan
                        ? $"Công ty {bai.DoanhNghiep?.TenDoanhNghiep} đã đồng ý mở thêm {yeuCau.SoLuongThemThucTe} chỉ tiêu cho vị trí {bai.TenViTri}."
                        : $"Công ty {bai.DoanhNghiep?.TenDoanhNghiep} đã từ chối mở thêm chỉ tiêu cho vị trí {bai.TenViTri}. Lý do: {yeuCau.LyDoTuChoi}",
                    $"/bai-tuyen-dung/{bai.Id}",
                    guiMail: false,
                    cancellationToken);
            }
            catch
            {
                // Lỗi thông báo không hỏng nghiệp vụ đã lưu.
            }
        }

        return MapYeuCau(yeuCau, bai.TenViTri, bai.DoanhNghiep?.TenDoanhNghiep);
    }

    public async Task<List<YeuCauThemSlotResponse>> DanhSachYeuCauAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenDoc();
        await LayDotAsync(maDot, cancellationToken);

        var items = await _db.YeuCauThemSlots.AsNoTracking()
            .Include(y => y.BaiTuyenDung).ThenInclude(b => b!.DoanhNghiep)
            .Where(y => y.MaDot == maDot)
            .OrderByDescending(y => y.NgayTao)
            .ToListAsync(cancellationToken);

        return items.Select(y => MapYeuCau(
            y,
            y.BaiTuyenDung?.TenViTri,
            y.BaiTuyenDung?.DoanhNghiep?.TenDoanhNghiep)).ToList();
    }

    private static YeuCauThemSlotResponse MapYeuCau(YeuCauThemSlot y, string? tenViTri, string? tenDn) => new()
    {
        MaYeuCau = y.Id,
        MaBai = y.MaBai,
        TenViTri = tenViTri,
        TenDoanhNghiep = tenDn,
        MaDot = y.MaDot,
        SoLuongCanThem = y.SoLuongCanThem,
        GhiChu = y.GhiChu,
        TrangThai = y.TrangThai,
        SoLuongThemThucTe = y.SoLuongThemThucTe,
        LyDoTuChoi = y.LyDoTuChoi,
        MaNguoiGui = y.MaNguoiGui,
        MaNguoiPhanHoi = y.MaNguoiPhanHoi,
        NgayPhanHoi = y.NgayPhanHoi,
        NgayTao = y.NgayTao
    };

    // -------------------------------------------------------------------
    // Random GVHD cân bằng tải
    // -------------------------------------------------------------------
    private static int GioiHanCuaGiangVien(GiangVien gv)
        => gv.SoSinhVienToiDa is > 0
            ? Math.Min(gv.SoSinhVienToiDa.Value, GioiHanP3.SoSinhVienToiDaCuaGiangVien)
            : int.MaxValue;

    private async Task<Dictionary<string, int>> LayTaiGvhdHienTaiAsync(
        string maDot, CancellationToken cancellationToken)
    {
        // Tải hiện tại: chỉ tính phiên CHÍNH đang DangThucTap của GV trong đợt (phiên phụ không tính tải hướng dẫn).
        var dem = await _db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == maDot && p.LaPhienChinh
                        && p.TrangThai == TrangThaiPhienOjt.DangThucTap
                        && p.MaGiangVien != null)
            .GroupBy(p => p.MaGiangVien!)
            .Select(g => new { MaGiangVien = g.Key, SoLuong = g.Count() })
            .ToListAsync(cancellationToken);

        return dem.ToDictionary(x => x.MaGiangVien, x => x.SoLuong, StringComparer.Ordinal);
    }

    public async Task<GvhdPreviewResponse> RandomGvhdPreviewAsync(
        string maDot,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGhi();
        await LayDotAsync(maDot, cancellationToken);

        // Chỉ phiên CHÍNH chưa có GVHD mới vào diện random (phiên phụ không gán GVHD qua đường này).
        var cacPhien = await _db.PhienOjts.AsNoTracking()
            .Include(p => p.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Where(p => p.MaDot == maDot
                        && p.LaPhienChinh
                        && p.TrangThai == TrangThaiPhienOjt.DangThucTap
                        && p.MaGiangVien == null)
            .ToListAsync(cancellationToken);

        var cacGv = await _db.GiangViens.AsNoTracking()
            .Include(g => g.NguoiDung)
            .ToListAsync(cancellationToken);

        var tai = new Dictionary<string, int>(StringComparer.Ordinal);
        var taiHienTai = await LayTaiGvhdHienTaiAsync(maDot, cancellationToken);
        foreach (var gv in cacGv)
            tai[gv.Id] = taiHienTai.GetValueOrDefault(gv.Id);

        var dsPhien = cacPhien.ToList();
        XaoTron(dsPhien);

        var ketQua = new GvhdPreviewResponse();
        foreach (var phien in dsPhien)
        {
            var ungVien = cacGv
                .Where(gv => tai[gv.Id] < GioiHanCuaGiangVien(gv))
                .ToList();
            if (ungVien.Count == 0)
            {
                ketQua.ChuaPhanDuoc.Add(new GvhdChuaPhanDuocItem
                {
                    MaPhien = phien.Id,
                    MaSinhVien = phien.MaSinhVien,
                    HoTenSv = phien.SinhVien?.NguoiDung.HoTen ?? string.Empty
                });
                continue;
            }

            var taiThapNhat = ungVien.Min(gv => tai[gv.Id]);
            var cacGvItNhat = ungVien.Where(gv => tai[gv.Id] == taiThapNhat).ToList();
            var gvDuocChon = cacGvItNhat[Random.Shared.Next(cacGvItNhat.Count)];
            tai[gvDuocChon.Id]++;

            ketQua.Assignments.Add(new GanGvhdItem
            {
                MaPhien = phien.Id,
                MaSinhVien = phien.MaSinhVien,
                HoTenSv = phien.SinhVien?.NguoiDung.HoTen ?? string.Empty,
                MaGiangVien = gvDuocChon.Id,
                TenGiangVien = gvDuocChon.NguoiDung?.HoTen ?? string.Empty
            });
        }

        return ketQua;
    }

    public async Task<GvhdConfirmResponse> RandomGvhdConfirmAsync(
        string maDot,
        GvhdConfirmRequest request,
        CancellationToken cancellationToken = default)
    {
        YeuCauQuyenGhi();
        await LayDotAsync(maDot, cancellationToken);

        if (request.Assignments is null || request.Assignments.Count == 0)
            throw Loi422("Danh sách gán GVHD không được để trống.", "assignments");

        var ketQua = new GvhdConfirmResponse();
        var now = DateTime.UtcNow;
        var thongBao = new List<(string MaNguoiDung, string MaPhien, string HoTenSv)>();

        var tx = await MoTransactionAsync(cancellationToken);
        try
        {
            var cacGv = await _db.GiangViens.AsNoTracking()
                .Include(g => g.NguoiDung)
                .ToListAsync(cancellationToken);
            var gvTheoId = cacGv.ToDictionary(g => g.Id, StringComparer.Ordinal);

            var tai = new Dictionary<string, int>(StringComparer.Ordinal);
            var taiHienTai = await LayTaiGvhdHienTaiAsync(maDot, cancellationToken);
            foreach (var gv in cacGv)
                tai[gv.Id] = taiHienTai.GetValueOrDefault(gv.Id);

            foreach (var cap in request.Assignments)
            {
                var phien = await _db.PhienOjts
                    .Include(p => p.SinhVien).ThenInclude(s => s!.NguoiDung)
                    .FirstOrDefaultAsync(p => p.Id == cap.MaPhien, cancellationToken);

                string? loi = null;
                if (phien is null || phien.MaDot != maDot)
                    loi = "Phiên không thuộc đợt này.";
                else if (!phien.LaPhienChinh)
                    loi = "Chỉ gán GVHD cho phiên chính.";
                else if (phien.TrangThai != TrangThaiPhienOjt.DangThucTap)
                    loi = "Phiên không còn ở trạng thái đang thực tập.";
                else if (phien.MaGiangVien is not null)
                    loi = "Phiên đã có giảng viên hướng dẫn.";
                else if (!gvTheoId.TryGetValue(cap.MaGiangVien, out var gv))
                    loi = "Giảng viên không tồn tại.";
                else if (tai[gv.Id] >= GioiHanCuaGiangVien(gv))
                    loi = $"Giảng viên {gv.NguoiDung?.HoTen} đã đủ tải tối đa.";

                if (loi is not null || phien is null)
                {
                    ketQua.ThatBai.Add(new GvhdThatBaiItem { MaPhien = cap.MaPhien, LyDo = loi ?? "Không hợp lệ." });
                    continue;
                }

                phien.MaGiangVien = cap.MaGiangVien;
                phien.NgaySua = now;
                tai[cap.MaGiangVien]++;
                ketQua.DaGan++;

                if (!string.IsNullOrWhiteSpace(phien.SinhVien?.MaNguoiDung))
                    thongBao.Add((gvTheoId[cap.MaGiangVien].NguoiDung?.Id ?? string.Empty, phien.Id,
                        phien.SinhVien?.NguoiDung.HoTen ?? string.Empty));
                if (!string.IsNullOrWhiteSpace(phien.SinhVien?.MaNguoiDung))
                    thongBao.Add((phien.SinhVien.MaNguoiDung, phien.Id,
                        phien.SinhVien.NguoiDung.HoTen ?? string.Empty));
            }

            await _db.SaveChangesAsync(cancellationToken);

            await _audit.GhiAsync(
                HanhDong.Sua, TenBang.PhienOjt, maDot,
                moTa: $"Random GVHD đợt: gán {ketQua.DaGan} phiên",
                giaTriMoi: new
                {
                    MaDot = maDot,
                    ketQua.DaGan,
                    SoThatBai = ketQua.ThatBai.Count,
                    VaiTroChinh = _currentUser.VaiTro,
                    VaiTroThaoTac = VaiTroGhiPhanCong
                },
                maNguoiDung: _currentUser.MaNguoiDung,
                ip: _currentUser.IpAddress,
                cancellationToken: cancellationToken);

            if (tx is not null) await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (tx is not null) await tx.RollbackAsync(cancellationToken);
            throw AppException.Conflict(
                "Dữ liệu phân công GVHD vừa thay đổi, vui lòng xem trước lại.");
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

        foreach (var (maNguoiDung, maPhien, hoTenSv) in thongBao.Where(t => !string.IsNullOrWhiteSpace(t.MaNguoiDung)))
        {
            try
            {
                await _notifier.GuiAsync(
                    maNguoiDung,
                    LoaiSuKienThongBao.HeThong,
                    "Phân công giảng viên hướng dẫn thực tập",
                    $"Bạn được phân công hướng dẫn/phụ trách phiên thực tập của sinh viên {hoTenSv}.",
                    $"/phien-ojt/{maPhien}",
                    guiMail: false,
                    cancellationToken);
            }
            catch
            {
                // Lỗi thông báo không hỏng nghiệp vụ đã lưu.
            }
        }

        return ketQua;
    }
}
