using System.Text.Json;
using Ojt.Application.Audit;
using Ojt.Application.Common;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Audit;

/// <summary>Ghi nhật ký hệ thống vào bảng nhat_ky_he_thong.</summary>
public class AuditLogger : IAuditLogger
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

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
        var log = new NhatKyHeThong
        {
            HanhDong = hanhDong,
            TenBang = tenBang,
            MaBanGhi = maBanGhi,
            MoTa = moTa,
            GiaTriCu = giaTriCu is null ? null : JsonSerializer.Serialize(giaTriCu, JsonOptions),
            GiaTriMoi = giaTriMoi is null ? null : JsonSerializer.Serialize(giaTriMoi, JsonOptions),
            MaNguoiDung = maNguoiDung,
            DiaChiIp = ip,
            NgayTao = DateTime.UtcNow
        };

        _db.NhatKyHeThongs.Add(log);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
