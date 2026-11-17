using Microsoft.Extensions.Logging;
using Ojt.Application.Audit;
using Ojt.Application.Common;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Implementation tạm thời khi chưa cấu hình SMTP: chỉ ghi log (không log nội dung email),
/// trả về false để tầng nghiệp vụ biết email CHƯA được gửi thật.
/// </summary>
public class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task<bool> GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[Email chưa cấu hình SMTP] Tới {Email} — tiêu đề: {TieuDe}",
            Mask.Email(denEmail),
            tieuDe);

        return Task.FromResult(false);
    }
}
