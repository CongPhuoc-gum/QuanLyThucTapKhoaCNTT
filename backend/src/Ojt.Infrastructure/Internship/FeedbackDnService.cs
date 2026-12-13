using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>
/// Feedback doanh nghiệp (Đợt 3B): SV đã hoàn thành phiên CHÍNH feedback 1 lần/phiên; uy tín DN tính từ feedback.
/// </summary>
public class FeedbackDnService : IFeedbackDnService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public FeedbackDnService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private bool LaDocUyTin => _currentUser.CacVaiTro.Any(v =>
        v is VaiTro.TrungBoMon or VaiTro.LanhDaoKhoa or VaiTro.Admin or VaiTro.GiaoVu);

    private static AppException Loi422(string noiDung, string truong)
        => new(noiDung, 422, new Dictionary<string, string[]> { [truong] = new[] { noiDung } });

    public async Task<FeedbackDnResponse> TaoAsync(
        TaoFeedbackDnRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Chỉ sinh viên được gửi feedback doanh nghiệp.");

        if (request.DiemHaiLong < 1 || request.DiemHaiLong > 5)
            throw Loi422("Điểm hài lòng phải từ 1 đến 5.", "diemHaiLong");

        var phien = await _db.PhienOjts
            .Include(p => p.SinhVien)
            .FirstOrDefaultAsync(p => p.Id == request.MaPhien, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        // Chỉ phiên của chính mình; truy cập chéo → 404.
        if (phien.SinhVien is null || phien.SinhVien.MaNguoiDung != _currentUser.MaNguoiDung)
            throw AppException.NotFound("Không tìm thấy phiên thực tập.");

        if (!phien.LaPhienChinh)
            throw Loi422("Chỉ feedback được phiên chính — phiên phụ không tính uy tín doanh nghiệp.", "maPhien");
        if (phien.TrangThai != TrangThaiPhienOjt.DaHoanThanh)
            throw Loi422("Chỉ feedback được phiên đã hoàn thành.", "maPhien");

        var feedbackCu = await _db.FeedbackDns.IgnoreQueryFilters()
            .FirstOrDefaultAsync(f => f.MaPhien == phien.Id, cancellationToken);
        if (feedbackCu is not null && !feedbackCu.DaXoa)
            throw AppException.Conflict("Phiên này đã được feedback. Mỗi phiên chỉ feedback một lần.");

        var moiTao = feedbackCu is null;
        var feedback = feedbackCu ?? new FeedbackDn
        {
            MaPhien = phien.Id,
            MaSinhVien = phien.MaSinhVien,
            MaDoanhNghiep = phien.MaDoanhNghiep
        };

        feedback.DiemHaiLong = request.DiemHaiLong;
        feedback.NhanXet = string.IsNullOrWhiteSpace(request.NhanXet) ? null : request.NhanXet.Trim();
        feedback.DaXoa = false;
        feedback.NgaySua = moiTao ? null : DateTime.UtcNow;

        if (moiTao) _db.FeedbackDns.Add(feedback);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            moiTao ? HanhDong.Them : HanhDong.Sua, TenBang.FeedbackDn, feedback.Id,
            moTa: "Sinh viên feedback doanh nghiệp",
            giaTriMoi: new
            {
                feedback.MaPhien,
                feedback.MaDoanhNghiep,
                feedback.DiemHaiLong,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = _currentUser.VaiTro
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        var daLoad = await _db.FeedbackDns.AsNoTracking()
            .Include(f => f.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(f => f.DoanhNghiep)
            .FirstAsync(f => f.Id == feedback.Id, cancellationToken);
        return Map(daLoad);
    }

    public async Task<List<FeedbackDnResponse>> CuaToiAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUser.IsInRole(VaiTro.SinhVien))
            throw AppException.Forbidden("Chỉ sinh viên sử dụng được chức năng này.");

        var items = await _db.FeedbackDns.AsNoTracking()
            .Include(f => f.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(f => f.DoanhNghiep)
            .Where(f => f.SinhVien != null && f.SinhVien.MaNguoiDung == _currentUser.MaNguoiDung)
            .OrderByDescending(f => f.NgayTao)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<UyTinDoanhNghiepResponse> UyTinCuaDoanhNghiepAsync(
        string maDoanhNghiep,
        CancellationToken cancellationToken = default)
    {
        if (!LaDocUyTin)
            throw AppException.Forbidden("Bạn không có quyền xem uy tín doanh nghiệp.");

        var coDn = await _db.DoanhNghieps.AnyAsync(d => d.Id == maDoanhNghiep, cancellationToken);
        if (!coDn)
            throw AppException.NotFound("Không tìm thấy doanh nghiệp.");

        var tatCa = await _db.FeedbackDns.AsNoTracking()
            .Include(f => f.SinhVien).ThenInclude(s => s!.NguoiDung)
            .Include(f => f.DoanhNghiep)
            .Where(f => f.MaDoanhNghiep == maDoanhNghiep)
            .OrderByDescending(f => f.NgayTao)
            .ToListAsync(cancellationToken);

        return new UyTinDoanhNghiepResponse
        {
            MaDoanhNghiep = maDoanhNghiep,
            SoLuong = tatCa.Count,
            DiemTrungBinh = tatCa.Count == 0
                ? null
                : Math.Round((decimal)tatCa.Average(f => f.DiemHaiLong), 2, MidpointRounding.AwayFromZero),
            DanhSach = tatCa.Take(20).Select(Map).ToList()
        };
    }

    private static FeedbackDnResponse Map(FeedbackDn f) => new()
    {
        MaFeedback = f.Id,
        MaPhien = f.MaPhien,
        MaSinhVien = f.MaSinhVien,
        HoTenSinhVien = f.SinhVien?.NguoiDung.HoTen,
        MaDoanhNghiep = f.MaDoanhNghiep,
        TenDoanhNghiep = f.DoanhNghiep?.TenDoanhNghiep,
        DiemHaiLong = f.DiemHaiLong,
        NhanXet = f.NhanXet,
        NgayTao = f.NgayTao
    };
}
