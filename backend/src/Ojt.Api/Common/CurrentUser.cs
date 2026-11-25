using System.Security.Claims;
using Ojt.Application.Common;

namespace Ojt.Api.Common;

/// <summary>Đọc thông tin người dùng hiện tại từ JWT của request.</summary>
public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUser(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private HttpContext? Context => _accessor.HttpContext;

    public string? MaNguoiDung => Context?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                                  ?? Context?.User.FindFirstValue("sub");

    public string? Email => Context?.User.FindFirstValue(ClaimTypes.Email)
                            ?? Context?.User.FindFirstValue("email");

    public string? VaiTro => LayClaim("vaiTroChinh")
                             ?? Context?.User.FindFirstValue(ClaimTypes.Role)
                             ?? Context?.User.FindFirstValue("role");

    public IReadOnlyList<string> CacVaiTro => Context?.User
        .FindAll(ClaimTypes.Role)
        .Select(c => c.Value)
        .Where(v => !string.IsNullOrWhiteSpace(v))
        .Distinct(StringComparer.Ordinal)
        .ToArray() ?? Array.Empty<string>();

    public string? MaSinhVien => LayClaim("maSinhVien");
    public string? MaGiangVien => LayClaim("maGiangVien");
    public string? MaDoanhNghiep => LayClaim("maDoanhNghiep");

    public string? IpAddress => Context?.Connection.RemoteIpAddress?.ToString();

    public bool IsAuthenticated => Context?.User.Identity?.IsAuthenticated ?? false;

    public bool IsInRole(string vaiTro)
        => CacVaiTro.Any(v => string.Equals(v, vaiTro, StringComparison.Ordinal));

    private string? LayClaim(string ten)
    {
        var giaTri = Context?.User.FindFirstValue(ten);
        return string.IsNullOrWhiteSpace(giaTri) ? null : giaTri;
    }
}
