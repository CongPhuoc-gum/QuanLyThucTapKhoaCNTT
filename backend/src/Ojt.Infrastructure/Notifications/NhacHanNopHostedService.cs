using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ojt.Application.Notifications;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Chạy job nhắc hạn nộp định kỳ (mặc định 12 giờ/lần, lần đầu sau 30 phút).
/// Có thể gọi thủ công qua API <c>POST /api/v1/thong-bao/nhac-han-nop</c>.
/// </summary>
public class NhacHanNopHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<NhacHanNopHostedService> _logger;

    public NhacHanNopHostedService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<NhacHanNopHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_configuration.GetValue("Notifications:NhacHanNop:Enabled", true))
        {
            _logger.LogInformation("[Nhắc hạn nộp] Đã tắt qua cấu hình.");
            return;
        }

        var delayLanDau = TimeSpan.FromMinutes(
            _configuration.GetValue("Notifications:NhacHanNop:InitialDelayMinutes", 30));
        var chuKy = TimeSpan.FromHours(
            _configuration.GetValue("Notifications:NhacHanNop:IntervalHours", 12));

        try
        {
            await Task.Delay(delayLanDau, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<INhacHanNopService>();
                await service.ChayAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Nhắc hạn nộp] Lần chạy thất bại, sẽ thử lại sau.");
            }

            try
            {
                await Task.Delay(chuKy, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
