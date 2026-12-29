using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Users;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Giáo vụ (và Admin) chỉ được cấp lại mật khẩu cho sinh viên về mật khẩu mặc định.
/// Các thao tác quản lý tài khoản khác nằm ở NguoiDungController (chỉ Admin).
/// </summary>
[ApiController]
[Route("api/v1/nguoi-dung")]
[Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
public class CapLaiMatKhauSinhVienController : ControllerBase
{
    private readonly IUserService _userService;

    public CapLaiMatKhauSinhVienController(IUserService userService)
    {
        _userService = userService;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Cấp lại mật khẩu cho sinh viên về mật khẩu mặc định.</summary>
    [HttpPost("{maNguoiDung}/dat-lai-mat-khau")]
    [ProducesResponseType(typeof(ApiResponse<TaoNguoiDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DatLaiMatKhau(string maNguoiDung, CancellationToken cancellationToken)
    {
        var data = await _userService.DatLaiMatKhauChoSinhVienAsync(maNguoiDung, cancellationToken);
        return Ok(ApiResponse<TaoNguoiDungResponse>.Ok(data, "Đã cấp lại mật khẩu cho sinh viên về mật khẩu mặc định.", TraceId));
    }
}
