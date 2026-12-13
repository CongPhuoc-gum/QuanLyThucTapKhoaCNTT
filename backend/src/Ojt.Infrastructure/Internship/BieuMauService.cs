using Microsoft.EntityFrameworkCore;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Internship;

/// <summary>Danh mục biểu mẫu: đọc mọi vai trò đăng nhập; tạo/sửa/xoá chỉ GiáoVu/Admin (gồm kiêm nhiệm).</summary>
public class BieuMauService : IBieuMauService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public BieuMauService(IAppDbContext db, ICurrentUser currentUser, IAuditLogger audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private string? VaiTroQuanLy => _currentUser.CacVaiTro
        .FirstOrDefault(v => v is VaiTro.GiaoVu or VaiTro.Admin);

    private void YeuCauQuyenQuanLy()
    {
        if (VaiTroQuanLy is null)
            throw AppException.Forbidden("Chỉ Giáo vụ hoặc Admin được quản lý danh mục biểu mẫu.");
    }

    private static string? ChuanHoa(string? giaTri)
        => string.IsNullOrWhiteSpace(giaTri) ? null : giaTri.Trim();

    public async Task<List<BieuMauResponse>> DanhSachAsync(CancellationToken cancellationToken = default)
    {
        var items = await _db.BieuMaus.AsNoTracking()
            .OrderBy(b => b.ThuTu)
            .ThenBy(b => b.TenBieuMau)
            .ToListAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<BieuMauResponse> TaoAsync(TaoBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = new BieuMau
        {
            TenBieuMau = request.TenBieuMau.Trim(),
            Loai = request.Loai.Trim(),
            FileUrl = ChuanHoa(request.FileUrl),
            GhiChu = ChuanHoa(request.GhiChu),
            ThuTu = request.ThuTu
        };

        _db.BieuMaus.Add(bieuMau);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Them, TenBang.BieuMau, bieuMau.Id,
            moTa: $"Thêm biểu mẫu {bieuMau.TenBieuMau}",
            giaTriMoi: new
            {
                bieuMau.TenBieuMau,
                bieuMau.Loai,
                bieuMau.FileUrl,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(bieuMau);
    }

    public async Task<BieuMauResponse> SuaAsync(string maBieuMau, SuaBieuMauRequest request, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = await _db.BieuMaus
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        var truoc = new { bieuMau.TenBieuMau, bieuMau.Loai, bieuMau.FileUrl, bieuMau.ThuTu };

        bieuMau.TenBieuMau = request.TenBieuMau.Trim();
        bieuMau.Loai = request.Loai.Trim();
        bieuMau.FileUrl = ChuanHoa(request.FileUrl);
        bieuMau.GhiChu = ChuanHoa(request.GhiChu);
        bieuMau.ThuTu = request.ThuTu;
        bieuMau.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Sua, TenBang.BieuMau, bieuMau.Id,
            moTa: "Cập nhật biểu mẫu",
            giaTriCu: truoc,
            giaTriMoi: new
            {
                bieuMau.TenBieuMau,
                bieuMau.Loai,
                bieuMau.FileUrl,
                VaiTroChinh = _currentUser.VaiTro,
                VaiTroThaoTac = VaiTroQuanLy
            },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);

        return Map(bieuMau);
    }

    public async Task XoaAsync(string maBieuMau, CancellationToken cancellationToken = default)
    {
        YeuCauQuyenQuanLy();

        var bieuMau = await _db.BieuMaus
            .FirstOrDefaultAsync(b => b.Id == maBieuMau, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy biểu mẫu.");

        bieuMau.DaXoa = true;
        bieuMau.NgaySua = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.GhiAsync(
            HanhDong.Xoa, TenBang.BieuMau, bieuMau.Id,
            moTa: "Xoá mềm biểu mẫu",
            giaTriCu: new { bieuMau.TenBieuMau, bieuMau.Loai },
            maNguoiDung: _currentUser.MaNguoiDung,
            ip: _currentUser.IpAddress,
            cancellationToken: cancellationToken);
    }

    private static BieuMauResponse Map(BieuMau b) => new()
    {
        MaBieuMau = b.Id,
        TenBieuMau = b.TenBieuMau,
        Loai = b.Loai,
        FileUrl = b.FileUrl,
        GhiChu = b.GhiChu,
        ThuTu = b.ThuTu,
        NgayTao = b.NgayTao
    };
}
