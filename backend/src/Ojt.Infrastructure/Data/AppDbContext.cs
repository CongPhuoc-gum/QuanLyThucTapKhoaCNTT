using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Data;

public class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<NguoiDung> NguoiDungs { get; set; }
    public DbSet<SinhVien> SinhViens { get; set; }
    public DbSet<GiangVien> GiangViens { get; set; }
    public DbSet<GiaoVu> GiaoVus { get; set; }
    public DbSet<DoanhNghiep> DoanhNghieps { get; set; }
    public DbSet<NhanVienDn> NhanVienDns { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Soft delete global query filter for all IDeleteAuditable entities
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IDeleteAuditable).IsAssignableFrom(entityType.ClrType))
            {
                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(IDeleteAuditable.DaXoa));
                var condition = Expression.MakeBinary(ExpressionType.Equal, property, Expression.Constant(false));
                var lambda = Expression.Lambda(condition, parameter);
                entityType.SetQueryFilter(lambda);
            }
        }
    }
}
