using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Infrastructure.Recruitment;

/// <summary>Danh mục ngành đào tạo (bảng nganh, seed từ chương trình đào tạo của trường).</summary>
public class NganhService : INganhService
{
    private readonly IAppDbContext _db;

    public NganhService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<NganhResponse>> DanhSachAsync(CancellationToken cancellationToken = default)
        => await _db.Nganhs.AsNoTracking()
            .OrderBy(n => n.ThuTu)
            .ThenBy(n => n.TenNganh)
            .Select(n => new NganhResponse
            {
                MaNganh = n.Id,
                TenNganh = n.TenNganh,
                TenKhoa = n.TenKhoa
            })
            .ToListAsync(cancellationToken);
}
