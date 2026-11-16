using Microsoft.EntityFrameworkCore;
using Ojt.Domain.Entities;

namespace Ojt.Application.Common;

/// <summary>
/// Truy cập DbContext từ tầng Application (không phụ thuộc implementation).
/// </summary>
public interface IAppDbContext
{
    DbSet<NguoiDung> NguoiDungs { get; }
    DbSet<SinhVien> SinhViens { get; }
    DbSet<GiangVien> GiangViens { get; }
    DbSet<GiaoVu> GiaoVus { get; }
    DbSet<DoanhNghiep> DoanhNghieps { get; }
    DbSet<NhanVienDn> NhanVienDns { get; }
    DbSet<NhatKyHeThong> NhatKyHeThongs { get; }
    DbSet<LanImport> LanImports { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
