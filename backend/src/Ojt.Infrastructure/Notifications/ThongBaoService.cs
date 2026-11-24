using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Infrastructure.Notifications;

/// <summary>Nghiệp vụ thông báo trong ứng dụng (P5.1).</summary>
public class ThongBaoService : IThongBaoService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IThongBaoNotifier _notifier;

    public ThongBaoService(IAppDbContext db, ICurrentUser currentUser, IThongBaoNotifier notifier)
    {
        _db = db;
        _currentUser = currentUser;
        _notifier = notifier;
    }

    private string MaNguoiDungHienTai()
        => _currentUser.MaNguoiDung ?? throw AppException.Unauthorized();

    public async Task<PagedResult<ThongBaoResponse>> DanhSachAsync(
        ThongBaoQuery query,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : Math.Min(query.PageSize, 200);

        var q = _db.ThongBaos.AsNoTracking().Where(x => x.MaNguoiDung == maNguoiDung);

        if (query.DaDoc.HasValue)
            q = q.Where(x => x.DaDoc == query.DaDoc.Value);

        if (!string.IsNullOrWhiteSpace(query.LoaiSuKien))
            q = q.Where(x => x.LoaiSuKien == query.LoaiSuKien);

        if (query.TuNgay.HasValue)
            q = q.Where(x => x.NgayTao >= query.TuNgay.Value);

        if (query.DenNgay.HasValue)
            q = q.Where(x => x.NgayTao <= query.DenNgay.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(x => x.NgayTao)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ThongBaoResponse>
        {
            Items = items.Select(ThongBaoMapper.Map).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<ThongBaoResponse> ChiTietAsync(
        string maThongBao,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        return ThongBaoMapper.Map(thongBao);
    }

    public async Task<SoChuaDocResponse> DemChuaDocAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var soChuaDoc = await _db.ThongBaos.AsNoTracking()
            .CountAsync(x => x.MaNguoiDung == maNguoiDung && !x.DaDoc, cancellationToken);

        return new SoChuaDocResponse { SoChuaDoc = soChuaDoc };
    }

    public async Task<ThongBaoResponse> DanhDauDaDocAsync(
        string maThongBao,
        CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        if (!thongBao.DaDoc)
        {
            thongBao.DaDoc = true;
            thongBao.NgayDoc = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return ThongBaoMapper.Map(thongBao);
    }

    public async Task<int> DanhDauTatCaDaDocAsync(CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var now = DateTime.UtcNow;

        var danhSach = await _db.ThongBaos
            .Where(x => x.MaNguoiDung == maNguoiDung && !x.DaDoc)
            .ToListAsync(cancellationToken);

        foreach (var thongBao in danhSach)
        {
            thongBao.DaDoc = true;
            thongBao.NgayDoc = now;
        }

        if (danhSach.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return danhSach.Count;
    }

    public async Task<GuiThongBaoResponse> GuiAsync(
        GuiThongBaoRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!VaiTro.LaQuanLyDaoTao(_currentUser.VaiTro))
            throw AppException.Forbidden("Chỉ giáo vụ hoặc admin được gửi thông báo.");

        if (!string.IsNullOrWhiteSpace(request.MaNguoiDung))
        {
            var tonTai = await _db.NguoiDungs.AsNoTracking()
                .AnyAsync(x => x.Id == request.MaNguoiDung, cancellationToken);

            if (!tonTai)
                throw AppException.NotFound("Không tìm thấy người nhận thông báo.");

            var ketQua = await _notifier.GuiAsync(
                request.MaNguoiDung,
                LoaiSuKienThongBao.HeThong,
                request.TieuDe,
                request.NoiDung,
                request.UrlDiDen,
                request.GuiMail,
                cancellationToken);

            if (ketQua is null)
                throw new AppException("Không gửi được thông báo.", 500);

            return new GuiThongBaoResponse
            {
                SoNguoiNhan = 1,
                ThongBaos = new[] { ketQua }
            };
        }

        var maNguoiDungs = await _db.NguoiDungs.AsNoTracking()
            .Where(x => x.VaiTro == request.VaiTro)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        if (maNguoiDungs.Count == 0)
            throw AppException.NotFound("Không có người dùng nào thuộc vai trò đã chọn.");

        var daGui = await _notifier.GuiNhieuAsync(
            maNguoiDungs,
            LoaiSuKienThongBao.HeThong,
            request.TieuDe,
            request.NoiDung,
            request.UrlDiDen,
            request.GuiMail,
            cancellationToken);

        return new GuiThongBaoResponse
        {
            SoNguoiNhan = daGui,
            ThongBaos = Array.Empty<ThongBaoResponse>()
        };
    }

    public async Task XoaAsync(string maThongBao, CancellationToken cancellationToken = default)
    {
        var maNguoiDung = MaNguoiDungHienTai();
        var thongBao = await _db.ThongBaos
            .FirstOrDefaultAsync(x => x.Id == maThongBao && x.MaNguoiDung == maNguoiDung, cancellationToken)
            ?? throw AppException.NotFound("Không tìm thấy thông báo.");

        thongBao.DaXoa = true;
        await _db.SaveChangesAsync(cancellationToken);
    }
}
