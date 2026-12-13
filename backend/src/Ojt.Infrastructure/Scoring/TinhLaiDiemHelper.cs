using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Tính lại điểm tổng kết theo trọng số động (Đợt 3A) — dùng CHUNG cho DiemTongKetService
/// và hai service chấm phiếu, để mọi đường ghi điểm đều cập nhật diem_tong trong cùng lần lưu.
/// </summary>
internal static class TinhLaiDiemHelper
{
    private static readonly TimeZoneInfo MuiGioVietNam = TimMuiGioVietNam();

    private static TimeZoneInfo TimMuiGioVietNam()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
                // Thử id tiếp theo (Windows vs IANA).
            }
        }

        return TimeZoneInfo.Utc;
    }

    /// <summary>
    /// Quá hạn nộp điểm của đợt → 409. So sánh theo giờ Việt Nam như các chỗ tính hạn khác;
    /// chưa đặt hạn (NULL) thì nhập điểm bình thường. KHÔNG áp cho khóa/mở khóa công bố điểm.
    /// </summary>
    public static void KiemTraConHanNhapDiem(DotOjt dot)
    {
        if (!dot.HanNopDiem.HasValue) return;

        var nowVn = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, MuiGioVietNam);
        var hanVn = TimeZoneInfo.ConvertTimeFromUtc(dot.HanNopDiem.Value, MuiGioVietNam);
        if (nowVn > hanVn)
        {
            throw AppException.Conflict("Đợt đã quá hạn nộp điểm, không thể nhập/chấm điểm nữa.");
        }
    }

    private sealed record ThanhPhanTinh(
        string MaThanhPhan,
        string TenThanhPhan,
        string LoaiNguoiCham,
        int TrongSo,
        decimal? Diem);

    /// <summary>
    /// Dữ liệu đầu vào đã gom cho một bản ghi điểm: cấu hình thành phần của đợt (đã có điểm từng
    /// thành phần áp quy tắc lõi-đầu-từ-phiếu/chính-từ-bảng diem_thanh_phan) + trạng thái rút/ngừng.
    /// </summary>
    private sealed record DuLieuTinh(
        List<ThanhPhanTinh> ThanhPhan,
        decimal? DiemThucTapSnapshot,
        decimal? DiemSanPhamSnapshot,
        bool RutHoacNgung);

    private static async Task<DuLieuTinh> LayDuLieuTinhAsync(
        IAppDbContext db, DiemTongKet ban, CancellationToken cancellationToken)
    {
        var phienChinh = await db.PhienOjts.AsNoTracking()
            .Where(p => p.MaDot == ban.MaDot && p.MaSinhVien == ban.MaSinhVien)
            .OrderByDescending(p => p.LaPhienChinh)
            .FirstOrDefaultAsync(cancellationToken);

        var rutHoacNgung = phienChinh?.TrangThai is TrangThaiPhienOjt.Rut or TrangThaiPhienOjt.Ngung;

        decimal? diemThucTap = null;
        decimal? diemSanPham = null;
        if (phienChinh is not null)
        {
            var maPhien = phienChinh.Id;
            // Ưu tiên phiếu đang theo dõi trong ChangeTracker (đang chấm/sửa trong cùng lần lưu chưa SaveChanges).
            var dgThucTap = db.ChangeTracker.Entries<DanhGiaThucTap>()
                               .Select(e => e.Entity)
                               .FirstOrDefault(x => x.MaPhien == maPhien)
                           ?? await db.DanhGiaThucTaps.AsNoTracking()
                               .FirstOrDefaultAsync(x => x.MaPhien == maPhien, cancellationToken);
            if (dgThucTap is not null
                && dgThucTap.TrangThai is TrangThaiDanhGia.DaCham or TrangThaiDanhGia.DaXacNhan)
            {
                diemThucTap = dgThucTap.DiemTong;
            }

            var dgSanPham = db.ChangeTracker.Entries<DanhGiaSanPham>()
                               .Select(e => e.Entity)
                               .FirstOrDefault(x => x.MaPhien == maPhien)
                           ?? await db.DanhGiaSanPhams.AsNoTracking()
                               .FirstOrDefaultAsync(x => x.MaPhien == maPhien, cancellationToken);
            if (dgSanPham is not null
                && dgSanPham.TrangThai is TrangThaiDanhGia.DaCham or TrangThaiDanhGia.DaXacNhan)
            {
                diemSanPham = dgSanPham.DiemTong;
            }
        }

        var cacThanhPhan = await db.DotThanhPhanDiems.AsNoTracking()
            .Where(t => t.MaDot == ban.MaDot)
            .OrderBy(t => t.ThuTu)
            .ThenBy(t => t.TenThanhPhan)
            .ToListAsync(cancellationToken);

        // Đợt cũ chưa có cấu hình động → fallback 2 đầu điểm lõi theo snapshot trọng số trên bản ghi (công thức cũ).
        if (cacThanhPhan.Count == 0)
        {
            return new DuLieuTinh(
                new List<ThanhPhanTinh>
                {
                    new(string.Empty, "Doanh nghiệp chấm", LoaiNguoiChamDiem.DoanhNghiep, ban.TrongSoDoanhNghiep, diemThucTap),
                    new(string.Empty, "Giảng viên hướng dẫn", LoaiNguoiChamDiem.GiangVienHD, ban.TrongSoGiangVien, diemSanPham)
                },
                diemThucTap,
                diemSanPham,
                rutHoacNgung);
        }

        var cacDiemThanhPhan = await db.DiemThanhPhans.AsNoTracking()
            .Where(d => d.MaDiemTongKet == ban.Id)
            .ToListAsync(cancellationToken);
        var diemTheoThanhPhan = cacDiemThanhPhan.ToDictionary(d => d.MaThanhPhan, d => d.Diem, StringComparer.Ordinal);

        // Phủ điểm thành phần ĐANG theo dõi nhưng chưa lưu (upsert trong cùng lần SaveChanges với TinhLai).
        foreach (var entry in db.ChangeTracker.Entries<DiemThanhPhan>())
        {
            if (entry.Entity.MaDiemTongKet != ban.Id) continue;
            if (entry.State == EntityState.Deleted || entry.Entity.DaXoa)
                diemTheoThanhPhan.Remove(entry.Entity.MaThanhPhan);
            else
                diemTheoThanhPhan[entry.Entity.MaThanhPhan] = entry.Entity.Diem;
        }

        var daLayDoanhNghiepDau = false;
        var daLayGiangVienDau = false;
        var ds = new List<ThanhPhanTinh>(cacThanhPhan.Count);
        foreach (var tp in cacThanhPhan)
        {
            decimal? diem;
            if (tp.LoaiNguoiCham == LoaiNguoiChamDiem.DoanhNghiep && !daLayDoanhNghiepDau)
            {
                diem = diemThucTap;
                daLayDoanhNghiepDau = true;
            }
            else if (tp.LoaiNguoiCham == LoaiNguoiChamDiem.GiangVienHD && !daLayGiangVienDau)
            {
                diem = diemSanPham;
                daLayGiangVienDau = true;
            }
            else
            {
                // GetValueOrDefault trả 0 cho key vắng mặt — phải TryGetValue để giữ NULL (thiếu điểm).
                diem = diemTheoThanhPhan.TryGetValue(tp.Id, out var diemDaNhap) ? diemDaNhap : (decimal?)null;
            }

            ds.Add(new ThanhPhanTinh(tp.Id, tp.TenThanhPhan, tp.LoaiNguoiCham, tp.TrongSo, diem));
        }

        return new DuLieuTinh(ds, diemThucTap, diemSanPham, rutHoacNgung);
    }

    /// <summary>Đọc (không ghi) điểm tự động + danh sách thành phần đã áp điểm cho một bản ghi.</summary>
    public static async Task<(decimal? DiemTuDong, List<(string MaThanhPhan, string TenThanhPhan, string LoaiNguoiCham, int TrongSo, decimal? Diem)> ThanhPhan)>
        TinhTuDongAsync(IAppDbContext db, DiemTongKet ban, CancellationToken cancellationToken)
    {
        var duLieu = await LayDuLieuTinhAsync(db, ban, cancellationToken);
        var diemTuDong = XepLoaiDiem.TinhDiemTuDongTuThanhPhan(
            duLieu.ThanhPhan.Select(t => (t.TrongSo, t.Diem)).ToList());
        var ds = duLieu.ThanhPhan
            .Select(t => (t.MaThanhPhan, t.TenThanhPhan, t.LoaiNguoiCham, t.TrongSo, t.Diem))
            .ToList();
        return (diemTuDong, ds);
    }

    /// <summary>
    /// Tính lại và GÁN lên bản ghi tracked (chưa lưu): đồng bộ snapshot diem_thuc_tap/diem_san_pham
    /// từ phiếu của phiên chính, diem_tong (kể cả NULL khi thiếu thành phần), và xep_loai theo
    /// điểm cuối cùng — đúng luồng chốt hiện hành. Việc SaveChanges do nơi gọi quyết định để
    /// nằm trong CÙNG lần lưu/transaction sẵn có của đường ghi điểm.
    /// </summary>
    public static async Task TinhLaiVaGanAsync(
        IAppDbContext db, DiemTongKet ban, CancellationToken cancellationToken = default)
    {
        var duLieu = await LayDuLieuTinhAsync(db, ban, cancellationToken);

        ban.DiemThucTap = duLieu.DiemThucTapSnapshot;
        ban.DiemSanPham = duLieu.DiemSanPhamSnapshot;

        var diemTuDong = XepLoaiDiem.TinhDiemTuDongTuThanhPhan(
            duLieu.ThanhPhan.Select(t => (t.TrongSo, t.Diem)).ToList());
        ban.DiemTong = diemTuDong;

        var diemCuoiCung = XepLoaiDiem.TinhDiemCuoiCung(diemTuDong, ban.DiemTongDieuChinh);
        ban.XepLoai = XepLoaiDiem.Tinh(diemCuoiCung, duLieu.RutHoacNgung);
    }

    /// <summary>Nạp đợt của phiên và kiểm tra còn hạn nộp điểm (409 quá hạn).</summary>
    public static async Task<DotOjt> LayDotVaKiemTraHanNhapDiemAsync(
        IAppDbContext db, string maDot, CancellationToken cancellationToken)
    {
        var dot = await db.DotOjts.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == maDot, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy đợt thực tập.");
        KiemTraConHanNhapDiem(dot);
        return dot;
    }

    /// <summary>Tiện ích cho các đường chấm phiếu: nạp/tính lại bản ghi điểm tổng kết của phiên (nếu đã có) trước khi lưu chung.</summary>
    public static async Task TinhLaiChoPhienAsync(
        IAppDbContext db, string maDot, string maSinhVien, CancellationToken cancellationToken = default)
    {
        var ban = await db.DiemTongKets
            .FirstOrDefaultAsync(x => x.MaDot == maDot && x.MaSinhVien == maSinhVien, cancellationToken);
        if (ban is null) return;

        await TinhLaiVaGanAsync(db, ban, cancellationToken);
    }
}
