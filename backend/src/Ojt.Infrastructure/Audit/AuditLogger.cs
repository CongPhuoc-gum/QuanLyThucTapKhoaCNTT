using System.Text.Json;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Audit;

/// <summary>Ghi nhật ký hệ thống vào bảng nhat_ky_he_thong.</summary>
public class AuditLogger : IAuditLogger
{
    private readonly IAppDbContext _db;

    public AuditLogger(IAppDbContext db)
    {
        _db = db;
    }

    public async Task GhiAsync(
        string hanhDong,
        string tenBang,
        string maBanGhi,
        string? moTa = null,
        object? giaTriCu = null,
        object? giaTriMoi = null,
        string? maNguoiDung = null,
        string? ip = null,
        CancellationToken cancellationToken = default)
    {
        _db.NhatKyHeThongs.Add(TaoBanGhi(
            hanhDong, tenBang, maBanGhi, moTa, giaTriCu, giaTriMoi, maNguoiDung, ip));

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Tạo entity nhật ký (chưa lưu) để caller có thể gộp vào một SaveChanges.</summary>
    public static NhatKyHeThong TaoBanGhi(
        string hanhDong,
        string tenBang,
        string maBanGhi,
        string? moTa = null,
        object? giaTriCu = null,
        object? giaTriMoi = null,
        string? maNguoiDung = null,
        string? ip = null)
    {
        return new NhatKyHeThong
        {
            HanhDong = hanhDong,
            TenBang = tenBang,
            MaBanGhi = maBanGhi,
            MoTa = moTa,
            GiaTriCu = giaTriCu is null ? null : JsonSerializer.Serialize(giaTriCu, AuditJson.Options),
            GiaTriMoi = giaTriMoi is null ? null : JsonSerializer.Serialize(giaTriMoi, AuditJson.Options),
            MaNguoiDung = maNguoiDung,
            DiaChiIp = ip,
            NgayTao = DateTime.UtcNow
        };
    }
}
