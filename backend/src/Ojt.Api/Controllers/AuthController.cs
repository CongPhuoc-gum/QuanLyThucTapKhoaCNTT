using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Auth;
using Ojt.Application.Auth.Dtos;

namespace Ojt.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var response = await _authService.LoginAsync(request, ipAddress);
        return Ok(new { success = true, data = response, message = "Đăng nhập thành công." });
    }

    [HttpPost("doi-mat-khau")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        // TODO: Get maNguoiDung from JWT claims
        var maNguoiDung = User.FindFirst("sub")?.Value ?? string.Empty;
        var response = await _authService.ChangePasswordAsync(maNguoiDung, request);
        if (!response.Success)
            return BadRequest(new { success = false, message = response.Message });
        return Ok(new { success = true, message = response.Message });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new { success = true, data = new { }, message = "Lấy thông tin người dùng." });
    }
}
