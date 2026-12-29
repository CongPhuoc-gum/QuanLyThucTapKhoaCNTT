using System.Net;

namespace Ojt.Infrastructure.Notifications;

/// <summary>Dựng bản HTML cho email thông báo (layout bảng tương thích Outlook/Gmail, header trường, nút mở web, footer).</summary>
public static class MailHtmlBuilder
{
    /// <summary>
    /// Các đoạn trông như thông tin đăng nhập/mật khẩu trong nội dung mail — chỉ giữ lại khi đúng là
    /// mẫu mail cấp tài khoản (MẫuMail.CapTaiKhoan); các luồng khác tự động che để tránh lộ mật khẩu qua mail thường.
    /// </summary>
    public static bool NoiDungChuaThongTinNhap(string noiDung)
    {
        if (string.IsNullOrWhiteSpace(noiDung)) return false;
        var khoa = System.Text.RegularExpressions.Regex.Replace(noiDung.ToLowerInvariant(), @"[^a-z0-9]", string.Empty);
        return khoa.Contains("matkhau") || khoa.Contains("dangnhap") || khoa.Contains("password") || khoa.Contains("taikhoan");
    }
    public static string Dung(string tieuDe, string noiDung, string? urlDiDen, string? publicBaseUrl, string? tenNguoiNhan = null, string? tokenTheoDoi = null)
    {
        var linkTuyetDoi = TaoLinkTuyetDoi(urlDiDen, publicBaseUrl);
        var loiChao = string.IsNullOrWhiteSpace(tenNguoiNhan)
            ? "Xin chào bạn,"
            : $"Xin chào {WebUtility.HtmlEncode(tenNguoiNhan.Trim())},";
        var cacDoan = (noiDung ?? string.Empty)
            .Split(['\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(d => $"<p style=\"margin:0 0 12px;line-height:1.55;color:#243447;\">{WebUtility.HtmlEncode(d.Trim())}</p>");
        var nutBam = string.IsNullOrWhiteSpace(linkTuyetDoi)
            ? string.Empty
            : $"""
              <table role="presentation" cellpadding="0" cellspacing="0" style="margin:20px 0 6px;">
                <tr><td style="border-radius:6px;background:#0f5aa8;">
                  <a href="{WebUtility.HtmlEncode(linkTuyetDoi)}" target="_blank" style="display:inline-block;padding:11px 22px;color:#ffffff;text-decoration:none;font-weight:600;font-size:14px;">Mở trong hệ thống OJT</a>
                </td></tr>
              </table>
              <p style="margin:8px 0 0;color:#5b6b7f;font-size:12px;word-break:break-all;">Hoặc mở liên kết: {WebUtility.HtmlEncode(linkTuyetDoi)}</p>
              """;

        // Pixel theo dõi mở mail + link chuyển hướng ghi nhận click (chỉ khi có token và PublicBaseUrl).
        var pixel = string.IsNullOrWhiteSpace(tokenTheoDoi) || string.IsNullOrWhiteSpace(publicBaseUrl)
            ? string.Empty
            : $"<img src=\"{WebUtility.HtmlEncode(publicBaseUrl.Trim().TrimEnd('/') + "/api/v1/thong-bao/px/" + tokenTheoDoi)}\" width=\"1\" height=\"1\" alt=\"\" style=\"display:none;\">";

        return $$"""
        <!doctype html>
        <html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head>
        <body style="margin:0;padding:0;background:#eef2f7;font-family:'Segoe UI',Arial,sans-serif;">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background:#eef2f7;padding:24px 12px;">
            <tr><td align="center">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:600px;background:#ffffff;border-radius:10px;overflow:hidden;border:1px solid #dbe4ef;">
                <tr><td style="background:#0f5aa8;padding:18px 24px;color:#ffffff;">
                  <div style="font-size:16px;font-weight:700;">Hệ thống Quản lý Thực tập tốt nghiệp (OJT)</div>
                  <div style="font-size:12px;opacity:.85;margin-top:2px;">Đại học Đà Nẵng - Trường Đại học Sư phạm Kỹ thuật · Khoa Công nghệ số</div>
                </td></tr>
                <tr><td style="padding:24px;">
                  <h1 style="margin:0 0 14px;font-size:19px;color:#123a63;">{{WebUtility.HtmlEncode(tieuDe)}}</h1>
                  <p style="margin:0 0 12px;line-height:1.55;color:#243447;">{{loiChao}}</p>
                  {{string.Join("", cacDoan)}}
                  {{nutBam}}{{pixel}}
                </td></tr>
                <tr><td style="padding:14px 24px;background:#f4f7fb;border-top:1px solid #dbe4ef;color:#5b6b7f;font-size:12px;line-height:1.6;">
                  Email này được gửi tự động từ Hệ thống OJT. Vui lòng không trả lời trực tiếp email này;<br>
                  liên hệ Giáo vụ hoặc Trưởng bộ môn Khoa Công nghệ số nếu cần hỗ trợ.
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body></html>
        """;
    }

    /// <summary>URL đích trong hệ thống -> link tuyệt đối bằng PublicBaseUrl (bỏ qua khi đã là link tuyệt đối).</summary>
    public static string? TaoLinkTuyetDoi(string? urlDiDen, string? publicBaseUrl)
    {
        if (string.IsNullOrWhiteSpace(urlDiDen)) return null;
        var url = urlDiDen.Trim();
        if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return url;
        if (string.IsNullOrWhiteSpace(publicBaseUrl)) return null;
        return publicBaseUrl.Trim().TrimEnd('/') + (url.StartsWith('/') ? url : "/" + url);
    }
}
