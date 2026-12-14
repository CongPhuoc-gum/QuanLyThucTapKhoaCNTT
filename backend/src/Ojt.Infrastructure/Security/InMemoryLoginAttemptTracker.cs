using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Ojt.Application.Security;

namespace Ojt.Infrastructure.Security;

/// <summary>
/// Bộ đếm sai mật khẩu lưu trong bộ nhớ tiến trình — chỉ là FALLBACK khi Redis tắt/không cấu hình
/// (RedisLoginAttemptTracker là đường chính khi hạ tầng bật Redis).
/// Cửa sổ 15 phút; đủ 5 lần sai => khóa tạm 15 phút; 10 lần => tầng AuthService khóa tài khoản.
/// </summary>
public class InMemoryLoginAttemptTracker : ILoginAttemptTracker
{
    private const int SoLanSaiToiDa = 5;
    private static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan CuaSoDem = TimeSpan.FromMinutes(30);

    private readonly IMemoryCache _cache;
    private readonly ConcurrentDictionary<string, DateTime> _khoaTam = new();

    public InMemoryLoginAttemptTracker(IMemoryCache cache)
    {
        _cache = cache;
    }

    public bool DangBiKhoa(string khoa, out TimeSpan conLai)
    {
        if (_khoaTam.TryGetValue(khoa, out var denLuc))
        {
            if (denLuc > DateTime.UtcNow)
            {
                conLai = denLuc - DateTime.UtcNow;
                return true;
            }

            _khoaTam.TryRemove(khoa, out _);
        }

        conLai = TimeSpan.Zero;
        return false;
    }

    public int GhiNhanSai(string khoa)
    {
        var key = $"dang-nhap-sai:{khoa}";
        var soLan = _cache.TryGetValue(key, out int hienTai) ? hienTai + 1 : 1;
        _cache.Set(key, soLan, CuaSoDem);

        if (soLan >= SoLanSaiToiDa)
            _khoaTam[khoa] = DateTime.UtcNow.Add(ThoiGianKhoa);

        return soLan;
    }

    public void Reset(string khoa)
    {
        _cache.Remove($"dang-nhap-sai:{khoa}");
        _khoaTam.TryRemove(khoa, out _);
    }
}
