namespace Ojt.Infrastructure.Notifications;

/// <summary>Cấu hình SMTP (Gmail thật hoặc MailHog khi phát triển).</summary>
public class SmtpOptions
{
    /// <summary>Bật gửi email thật; FALSE = chỉ ghi log (không làm fail nghiệp vụ).</summary>
    public bool Enabled { get; set; }

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;

    /// <summary>Gmail dùng TRUE (STARTTLS); MailHog dùng FALSE.</summary>
    public bool UseSsl { get; set; }

    public string? UserName { get; set; }
    public string? Password { get; set; }

    public string FromEmail { get; set; } = "no-reply@ojt.ute.udn.vn";
    public string FromName { get; set; } = "Hệ thống OJT";

    /// <summary>Domain web công khai để dựng link tuyệt đối trong email (VD https://ojt-ute.vercel.app); trống = dùng FromEmail domain.</summary>
    public string PublicBaseUrl { get; set; } = string.Empty;
}
