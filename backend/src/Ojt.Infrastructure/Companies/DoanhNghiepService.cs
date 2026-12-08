using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;

namespace Ojt.Infrastructure.Companies;

/// <summary>
/// Danh sách doanh nghiệp cho ô chọn. Trước đây frontend phải suy ra từ bài tuyển dụng,
/// nên doanh nghiệp tạo bằng import/tờ trình không hiện ra.
/// </summary>
public class DoanhNghiepService : IDoanhNghiepService
{
    private readonly IAppDbContext _db;

    public DoanhNghiepService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<List<DoanhNghiepLookupResponse>> DanhSachAsync(
        string? tuKhoa,
        CancellationToken cancellationToken = default)
    {
        var q = _db.DoanhNghieps.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var tk = tuKhoa.Trim().ToLower();
            q = q.Where(d => d.TenDoanhNghiep.ToLower().Contains(tk)
                             || d.MaSoThue.ToLower().Contains(tk));
        }

        return await q
            .OrderBy(d => d.TenDoanhNghiep)
            .Select(d => new DoanhNghiepLookupResponse
            {
                MaDoanhNghiep = d.Id,
                TenDoanhNghiep = d.TenDoanhNghiep,
                MaSoThue = d.MaSoThue,
                DiaChiTruSo = d.DiaChiTruSo,
                LoaiDoanhNghiep = d.LoaiDoanhNghiep,
                TrangThai = d.TrangThai
            })
            .ToListAsync(cancellationToken);
    }
}
