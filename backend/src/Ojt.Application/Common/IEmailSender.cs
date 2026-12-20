namespace Ojt.Application.Common;

/// <summary>
/// Gửi email thông báo cho người dùng.
/// MVP chưa cấu hình SMTP nên implementation chỉ ghi log và trả false;
/// khi có SMTP chỉ cần thay implementation, không đổi code nghiệp vụ.
/// </summary>
public interface IEmailSender
{
    Task<bool> GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken cancellationToken = default);

    /// <summary>Gửi email kèm bản HTML (trang trí) — bản text thuần vẫn được tạo từ noiDung cho client không hỗ trợ HTML.</summary>
    Task<bool> GuiHtmlAsync(string denEmail, string tieuDe, string noiDungText, string noiDungHtml, CancellationToken cancellationToken = default)
        => GuiAsync(denEmail, tieuDe, noiDungText, cancellationToken);
}
