using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Users;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Quản lý tài khoản người dùng — chỉ Admin và Giáo vụ (P1.4 – P1.7).
/// </summary>
[ApiController]
[Route("api/v1/nguoi-dung")]
[Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu}")]
public class NguoiDungController : ControllerBase
{
    private readonly IUserService _userService;

    public NguoiDungController(IUserService userService)
    {
        _userService = userService;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách người dùng có phân trang, lọc theo vai trò / trạng thái / từ khóa.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NguoiDungResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DanhSach([FromQuery] NguoiDungQuery query, CancellationToken cancellationToken)
    {
        var data = await _userService.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<NguoiDungResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một người dùng.</summary>
    [HttpGet("{maNguoiDung}")]
    [ProducesResponseType(typeof(ApiResponse<NguoiDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maNguoiDung, CancellationToken cancellationToken)
    {
        var data = await _userService.ChiTietAsync(maNguoiDung, cancellationToken);
        return Ok(ApiResponse<NguoiDungResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Cấp tài khoản mới (kèm hồ sơ kế thừa theo vai trò).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TaoNguoiDungResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoNguoiDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _userService.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<TaoNguoiDungResponse>.Ok(data, "Cấp tài khoản thành công.", TraceId));
    }

    /// <summary>Đặt lại mật khẩu của một tài khoản về mật khẩu mặc định.</summary>
    [HttpPost("{maNguoiDung}/dat-lai-mat-khau")]
    [ProducesResponseType(typeof(ApiResponse<TaoNguoiDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DatLaiMatKhau(string maNguoiDung, CancellationToken cancellationToken)
    {
        var data = await _userService.DatLaiMatKhauAsync(maNguoiDung, cancellationToken);
        return Ok(ApiResponse<TaoNguoiDungResponse>.Ok(data, "Đã đặt lại mật khẩu về mặc định.", TraceId));
    }

    /// <summary>Cập nhật thông tin người dùng.</summary>
    [HttpPut("{maNguoiDung}")]
    [ProducesResponseType(typeof(ApiResponse<NguoiDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Sua(string maNguoiDung, [FromBody] SuaNguoiDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _userService.SuaAsync(maNguoiDung, request, cancellationToken);
        return Ok(ApiResponse<NguoiDungResponse>.Ok(data, "Cập nhật thành công.", TraceId));
    }

    /// <summary>Khóa tài khoản.</summary>
    [HttpPatch("{maNguoiDung}/khoa")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Khoa(string maNguoiDung, [FromBody] KhoaTaiKhoanRequest request, CancellationToken cancellationToken)
    {
        await _userService.KhoaAsync(maNguoiDung, request, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã khóa tài khoản.", TraceId));
    }

    /// <summary>Mở khóa tài khoản.</summary>
    [HttpPatch("{maNguoiDung}/mo-khoa")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MoKhoa(string maNguoiDung, CancellationToken cancellationToken)
    {
        await _userService.MoKhoaAsync(maNguoiDung, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã mở khóa tài khoản.", TraceId));
    }

    /// <summary>Xóa mềm tài khoản.</summary>
    [HttpDelete("{maNguoiDung}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(string maNguoiDung, CancellationToken cancellationToken)
    {
        await _userService.XoaAsync(maNguoiDung, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xóa tài khoản.", TraceId));
    }

    /// <summary>Cấp tài khoản hàng loạt (import danh sách).</summary>
    [HttpPost("import")]
    [ProducesResponseType(typeof(ApiResponse<ImportNguoiDungResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Import([FromBody] ImportNguoiDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _userService.ImportAsync(request, cancellationToken);
        return Ok(ApiResponse<ImportNguoiDungResponse>.Ok(data, "Import hoàn tất.", TraceId));
    }
}
