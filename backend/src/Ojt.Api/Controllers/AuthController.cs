using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Auth;
using Ojt.Application.Auth.Dtos;
using Ojt.Application.Common;

namespace Ojt.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthService authService, ICurrentUser currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Đăng nhập bằng email + mật khẩu, trả JWT access + refresh token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status423Locked)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var data = await _authService.LoginAsync(request, ip, cancellationToken);
        return Ok(ApiResponse<LoginResponse>.Ok(data, "Đăng nhập thành công.", TraceId));
    }

    /// <summary>Cấp lại access token từ refresh token.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<LoginResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var data = await _authService.RefreshAsync(request.RefreshToken, ip, cancellationToken);
        return Ok(ApiResponse<LoginResponse>.Ok(data, "Cấp lại token thành công.", TraceId));
    }

    /// <summary>Đổi mật khẩu (bắt buộc ở lần đăng nhập đầu tiên).</summary>
    [HttpPost("doi-mat-khau")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DoiMatKhau([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var maNguoiDung = _currentUser.MaNguoiDung ?? throw AppException.Unauthorized();

        await _authService.DoiMatKhauAsync(maNguoiDung, request, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null!, "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.", TraceId));
    }

    /// <summary>Đăng xuất (thu hồi refresh token phía client).</summary>
    [HttpPost("dang-xuat")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DangXuat(CancellationToken cancellationToken)
    {
        var maNguoiDung = _currentUser.MaNguoiDung ?? throw AppException.Unauthorized();

        await _authService.DangXuatAsync(maNguoiDung, cancellationToken);

        return Ok(ApiResponse<object>.Ok(null!, "Đăng xuất thành công.", TraceId));
    }

    /// <summary>Thông tin người dùng đang đăng nhập.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<ThongTinNguoiDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var maNguoiDung = _currentUser.MaNguoiDung ?? throw AppException.Unauthorized();

        var data = await _authService.LayThongTinAsync(maNguoiDung, cancellationToken);

        return Ok(ApiResponse<ThongTinNguoiDungResponse>.Ok(data, "Lấy thông tin người dùng thành công.", TraceId));
    }
}
