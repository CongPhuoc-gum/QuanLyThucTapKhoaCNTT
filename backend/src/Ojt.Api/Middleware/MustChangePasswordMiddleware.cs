using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Ojt.Api.Common;
using Ojt.Application.Common;
using Ojt.Infrastructure.Auth;

namespace Ojt.Api.Middleware;

/// <summary>
/// P1.3 — Chặn mọi API (trừ đổi mật khẩu / đăng xuất / xem thông tin) khi tài khoản
/// còn cờ phai_doi_mat_khau = true.
/// </summary>
public class MustChangePasswordMiddleware
{
    private static readonly string[] ChoPhep =
    {
        "/api/v1/auth/doi-mat-khau",
        "/api/v1/auth/dang-xuat",
        "/api/v1/auth/me",
        "/api/v1/auth/refresh"
    };

    private readonly RequestDelegate _next;

    public MustChangePasswordMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IAppDbContext db)
    {
        var user = context.User;

        if (user.Identity?.IsAuthenticated == true &&
            user.FindFirstValue(JwtTokenService.ClaimPhaiDoiMatKhau) == "true")
        {
            var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

            if (!ChoPhep.Any(p => path.StartsWith(p)))
            {
                // Token có thể cũ: kiểm tra lại DB trước khi chặn
                var maNguoiDung = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");

                var conPhaiDoi = maNguoiDung is not null && await db.NguoiDungs
                    .AnyAsync(n => n.Id == maNguoiDung && n.PhaiDoiMatKhau);

                if (conPhaiDoi)
                {
                    await ApiErrorWriter.WriteAsync(
                        context,
                        StatusCodes.Status403Forbidden,
                        "Bạn phải đổi mật khẩu trước khi sử dụng hệ thống.",
                        new Dictionary<string, string[]>
                        {
                            ["phaiDoiMatKhau"] = new[] { "Gọi POST /api/v1/auth/doi-mat-khau để đổi mật khẩu." }
                        });
                    return;
                }
            }
        }

        await _next(context);
    }
}
