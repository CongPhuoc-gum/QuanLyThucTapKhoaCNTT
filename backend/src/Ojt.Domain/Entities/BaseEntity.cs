namespace Ojt.Domain.Entities;

public interface IDeleteAuditable
{
    bool DaXoa { get; set; }
}

public abstract class BaseEntity
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgaySua { get; set; }
    public bool DaXoa { get; set; } = false;
}
