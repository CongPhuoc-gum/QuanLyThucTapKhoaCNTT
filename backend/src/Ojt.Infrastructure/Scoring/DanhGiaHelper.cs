using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Scoring;

/// <summary>
/// Tiện ích dùng chung cho 2 phiếu đánh giá P4: đọc/ghi JSON <c>diem_chi_tiet</c>,
/// lấy mã hồ sơ của người dùng hiện tại và kiểm tra bộ rubric trước khi chấm.
/// </summary>
internal static class DanhGiaHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Quyền XEM phiếu chấm toàn bộ: chỉ Admin/Giáo vụ (kể cả kiêm nhiệm lãnh đạo).
    /// Lãnh đạo THUẦN (chỉ TrungBoMon/TrungKhoa/LanhDaoKhoa) KHÔNG xem phiếu qua API theo chốt
    /// "lãnh đạo không xem phiếu chấm" — rơi xuống các nhánh DataScope còn lại (GVHD chỉ phiên mình...).
    /// Hàm chấm/sửa/xác nhận giữ nguyên quyền riêng, không dùng helper này.
    /// </summary>
    public static bool LaXemToanBoPhieu(ICurrentUser currentUser)
        => currentUser.CacVaiTro.Any(v => v is VaiTro.Admin or VaiTro.GiaoVu);

    public static string GhiDiemJson(IReadOnlyCollection<DiemTieuChiRubric> ds)
        => JsonSerializer.Serialize(ds, JsonOptions);

    public static List<DiemTieuChiResponse> DocDiemJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new List<DiemTieuChiResponse>();

        try
        {
            var ds = JsonSerializer.Deserialize<List<DiemTieuChiRubric>>(json, JsonOptions);
            if (ds is null) return new List<DiemTieuChiResponse>();

            return ds.Select(x => new DiemTieuChiResponse
            {
                MaTieuChi = x.MaTieuChi,
                TenTieuChi = x.TenTieuChi,
                TrongSo = x.TrongSo,
                Diem = x.Diem
            }).ToList();
        }
        catch (JsonException)
        {
            return new List<DiemTieuChiResponse>();
        }
    }

    /// <summary>
    /// Kiểm tra bộ rubric đúng đợt, đúng loại, đang hoạt động, tổng trọng số 100
    /// và điểm gửi lên khớp đúng danh sách tiêu chí. Trả về điểm đã chuẩn hoá theo thứ tự tiêu chí.
    /// </summary>
    public static async Task<(BoRubric Bo, List<DiemTieuChiRubric> Diem)> KiemTraRubricAsync(
        IAppDbContext db,
        string maBoRubric,
        string maDot,
        string loai,
        IReadOnlyCollection<DiemTieuChiRequest> diemGui,
        CancellationToken cancellationToken)
    {
        var bo = await db.BoRubrics.AsNoTracking()
                      .Include(x => x.TieuChis)
                      .FirstOrDefaultAsync(x => x.Id == maBoRubric, cancellationToken)
                  ?? throw AppException.NotFound("Không tìm thấy bộ rubric.");

        if (bo.MaDot != maDot)
            throw Loi422("maBoRubric", "Bộ rubric không thuộc đợt thực tập của phiên.");

        if (bo.Loai != loai)
            throw Loi422("maBoRubric", $"Bộ rubric phải là loại {loai} cho phiếu chấm này.");

        if (bo.TrangThai != TrangThaiBoRubric.DangHoatDong)
            throw AppException.Conflict("Bộ rubric đã ngưng hoạt động, không thể chấm điểm.");

        var tieuChis = bo.TieuChis.Where(t => !t.DaXoa).OrderBy(t => t.ThuTu).ToList();

        if (tieuChis.Count == 0)
            throw AppException.Conflict("Bộ rubric không có tiêu chí nào.");

        var tongTrongSo = tieuChis.Sum(t => t.TrongSo);
        if (tongTrongSo != GioiHanP4.TongTrongSo)
        {
            throw AppException.Conflict(
                $"Bộ rubric không hợp lệ: tổng trọng số phải bằng {GioiHanP4.TongTrongSo} (hiện {tongTrongSo}).");
        }

        if (diemGui.Count != tieuChis.Count)
            throw Loi422("diemChiTiet", "Phải chấm đủ tất cả tiêu chí của bộ rubric.");

        if (diemGui.Select(d => d.MaTieuChi).Distinct().Count() != diemGui.Count)
            throw Loi422("diemChiTiet", "Mỗi tiêu chí chỉ được chấm một lần.");

        var thieu = tieuChis.Where(t => diemGui.All(d => d.MaTieuChi != t.Id)).ToList();
        if (thieu.Count > 0)
        {
            throw Loi422(
                "diemChiTiet",
                "Thiếu điểm các tiêu chí: " + string.Join(", ", thieu.Select(t => t.TenTieuChi)) + ".");
        }

        var thua = diemGui.Where(d => tieuChis.All(t => t.Id != d.MaTieuChi)).ToList();
        if (thua.Count > 0)
        {
            throw Loi422(
                "diemChiTiet",
                "Có mã tiêu chí không thuộc bộ rubric: " + string.Join(", ", thua.Select(d => d.MaTieuChi)) + ".");
        }

        var ngoaiPhamVi = diemGui
            .Where(d => d.Diem < GioiHanP4.DiemTieuChiNhoNhat || d.Diem > GioiHanP4.DiemTieuChiLonNhat)
            .ToList();

        if (ngoaiPhamVi.Count > 0)
        {
            throw Loi422(
                "diemChiTiet",
                $"Điểm mỗi tiêu chí phải từ {GioiHanP4.DiemTieuChiNhoNhat} đến {GioiHanP4.DiemTieuChiLonNhat}.");
        }

        var diem = tieuChis.Select(t => new DiemTieuChiRubric(
            t.Id,
            t.TenTieuChi,
            t.TrongSo,
            diemGui.First(d => d.MaTieuChi == t.Id).Diem)).ToList();

        return (bo, diem);
    }

    public static AppException Loi422(string field, string message)
        => new(message, 422, new Dictionary<string, string[]> { [field] = new[] { message } });

    public static Task<string?> LayMaSinhVienCuaToiAsync(
        IAppDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
        => db.SinhViens.AsNoTracking()
            .Where(s => s.MaNguoiDung == currentUser.MaNguoiDung)
            .Select(s => (string?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public static Task<string?> LayMaGiangVienCuaToiAsync(
        IAppDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
        => db.GiangViens.AsNoTracking()
            .Where(g => g.MaNguoiDung == currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public static Task<string?> LayMaDoanhNghiepCuaToiAsync(
        IAppDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
        => db.NhanVienDns.AsNoTracking()
            .Where(n => n.MaNguoiDung == currentUser.MaNguoiDung)
            .Select(n => (string?)n.MaDoanhNghiep)
            .FirstOrDefaultAsync(cancellationToken);

    public static Task<NhanVienDn?> LayNhanVienCuaToiAsync(
        IAppDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
        => db.NhanVienDns.AsNoTracking()
            .FirstOrDefaultAsync(n => n.MaNguoiDung == currentUser.MaNguoiDung, cancellationToken);
}
