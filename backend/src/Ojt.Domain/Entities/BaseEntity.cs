namespace Ojt.Domain.Entities;

/// <summary>Đánh dấu entity có soft delete (cột da_xoa).</summary>
public interface IDeleteAuditable
{
    bool DaXoa { get; set; }
}

/// <summary>
/// Lớp cơ sở cho mọi entity nghiệp vụ:
/// - Id: PK CHAR(36) UUID (map sang cột ma_*)
/// - NgayTao / NgaySua / DaXoa: cột hệ thống
/// </summary>
public abstract class BaseEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public DateTime NgayTao { get; set; } = DateTime.UtcNow;

    public DateTime? NgaySua { get; set; }

    public bool DaXoa { get; set; }
}
