using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Ojt.Application.Security;
using StackExchange.Redis;

namespace Ojt.Infrastructure.Security;

/// <summary>
/// Bộ đếm sai mật khẩu dùng Redis (P5.3) để nhiều instance API dùng chung.
/// Nếu Redis chưa sẵn sàng hoặc chưa cấu hình, tự động fallback về bộ nhớ tiến trình.
/// Cửa sổ 30 phút; đủ 5 lần sai =&gt; khóa 15 phút; 10 lần =&gt; AuthService khóa tài khoản.
/// Không lưu bộ đếm sai mật khẩu vào DB.
/// </summary>
public class RedisLoginAttemptTracker : ILoginAttemptTracker
{
    private const int SoLanSaiToiDa = 5;
    private static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan CuaSoDem = TimeSpan.FromMinutes(30);
    private const string TienToDem = "ojt:dang-nhap-sai:";
    private const string TienToKhoa = "ojt:dang-nhap-khoa:";

    private readonly IDatabase? _redis;
    private readonly InMemoryLoginAttemptTracker _fallback;
    private readonly ILogger<RedisLoginAttemptTracker> _logger;

    public RedisLoginAttemptTracker(
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<RedisLoginAttemptTracker> logger)
    {
        _fallback = new InMemoryLoginAttemptTracker(cache);
        _logger = logger;

        if (!configuration.GetValue("Redis:Enabled", false))
            return;

        var connectionString = configuration["Redis:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        try
        {
            var options = ConfigurationOptions.Parse(connectionString);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 1500;
            options.SyncTimeout = 1500;
            options.ConnectRetry = 1;

            var multiplexer = ConnectionMultiplexer.Connect(options);
            _redis = multiplexer.GetDatabase();
            _logger.LogInformation("[Redis] Đã kết nối cho bộ đếm đăng nhập sai.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Redis] Không kết nối được, dùng bộ đếm in-memory tạm thời.");
        }
    }

    public bool DangBiKhoa(string khoa, out TimeSpan conLai)
    {
        if (_redis is not null)
        {
            try
            {
                var ttl = _redis.KeyTimeToLive(TienToKhoa + khoa);
                if (ttl.HasValue && ttl.Value > TimeSpan.Zero)
                {
                    conLai = ttl.Value;
                    return true;
                }

                conLai = TimeSpan.Zero;
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Redis] Lỗi đọc khóa đăng nhập, dùng in-memory.");
            }
        }

        return _fallback.DangBiKhoa(khoa, out conLai);
    }

    public int GhiNhanSai(string khoa)
    {
        if (_redis is not null)
        {
            try
            {
                var key = TienToDem + khoa;
                var soLan = _redis.StringIncrement(key);
                if (soLan == 1)
                    _redis.KeyExpire(key, CuaSoDem);

                if (soLan >= SoLanSaiToiDa)
                    _redis.StringSet(TienToKhoa + khoa, "1", ThoiGianKhoa);

                return (int)soLan;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Redis] Lỗi ghi nhận đăng nhập sai, dùng in-memory.");
            }
        }

        return _fallback.GhiNhanSai(khoa);
    }

    public void Reset(string khoa)
    {
        if (_redis is not null)
        {
            try
            {
                _redis.KeyDelete(new RedisKey[] { TienToDem + khoa, TienToKhoa + khoa });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Redis] Lỗi xoá bộ đếm đăng nhập sai.");
            }
        }

        _fallback.Reset(khoa);
    }
}
