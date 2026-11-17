namespace Ojt.Application.Common;

/// <summary>
/// Gửi email thông báo cho người dùng.
/// MVP chưa cấu hình SMTP nên implementation chỉ ghi log và trả false;
/// khi có SMTP chỉ cần thay implementation, không đổi code nghiệp vụ.
/// </summary>
public interface IEmailSender
{
    Task<bool> GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken cancellationToken = default);
}
