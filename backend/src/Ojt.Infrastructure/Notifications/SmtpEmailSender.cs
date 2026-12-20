using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ojt.Application.Common;

namespace Ojt.Infrastructure.Notifications;

/// <summary>
/// Gửi email qua SMTP (Gmail hoặc MailHog). Cấu hình ở section <c>Smtp</c>.
/// Khi <c>Smtp:Enabled = false</c> (hoặc gửi lỗi) thì trả FALSE và chỉ ghi log,
/// không được làm hỏng nghiệp vụ chính.
/// </summary>
public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<bool> GuiAsync(
        string denEmail,
        string tieuDe,
        string noiDung,
        CancellationToken cancellationToken = default)
        => await GuiCoHtmlAsync(denEmail, tieuDe, noiDung, null, null, cancellationToken);

    public async Task<bool> GuiHtmlAsync(
        string denEmail,
        string tieuDe,
        string noiDungText,
        string noiDungHtml,
        CancellationToken cancellationToken = default)
        => await GuiCoHtmlAsync(denEmail, tieuDe, noiDungText, noiDungHtml, _options.PublicBaseUrl, cancellationToken);

    private async Task<bool> GuiCoHtmlAsync(
        string denEmail,
        string tieuDe,
        string noiDung,
        string? noiDungHtml,
        string? publicBaseUrl,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "[Email] Chưa bật SMTP (Smtp:Enabled=false) — bỏ qua gửi tới {Email}, tiêu đề: {TieuDe}.",
                denEmail, tieuDe);
            return false;
        }

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_options.FromEmail, _options.FromName),
                Subject = tieuDe,
                Body = noiDung,
                IsBodyHtml = false,
                BodyEncoding = System.Text.Encoding.UTF8,
                SubjectEncoding = System.Text.Encoding.UTF8
            };
            if (!string.IsNullOrWhiteSpace(noiDungHtml))
            {
                var htmlView = AlternateView.CreateAlternateViewFromString(
                    noiDungHtml, System.Text.Encoding.UTF8, "text/html");
                message.AlternateViews.Add(htmlView);
            }
            message.To.Add(denEmail);

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Timeout = 15000
            };

            if (!string.IsNullOrWhiteSpace(_options.UserName))
                client.Credentials = new NetworkCredential(_options.UserName, _options.Password);

            await client.SendMailAsync(message, cancellationToken);

            _logger.LogInformation("[Email] Đã gửi tới {Email}: {TieuDe}.", denEmail, tieuDe);
            return true;
        }
        catch (Exception ex)
        {
            // Không log nội dung email (AGENTS.md mục 9)
            _logger.LogWarning(ex, "[Email] Gửi thất bại tới {Email}: {TieuDe}.", denEmail, tieuDe);
            return false;
        }
    }
}
