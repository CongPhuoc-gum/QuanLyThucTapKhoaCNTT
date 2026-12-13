using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>Danh mục biểu mẫu (link ngoài): đọc mọi vai trò đăng nhập, GiáoVu/Admin quản lý (Đợt 2A).</summary>
[ApiController]
[Route("api/v1/bieu-mau")]
[Authorize]
public class BieuMauController : ControllerBase
{
    private readonly IBieuMauService _service;

    public BieuMauController(IBieuMauService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách biểu mẫu theo thứ tự cấu hình.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<BieuMauResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(cancellationToken);
        return Ok(ApiResponse<List<BieuMauResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Thêm biểu mẫu (GiáoVu/Admin).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BieuMauResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoBieuMauRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BieuMauResponse>.Ok(data, "Đã thêm biểu mẫu.", TraceId));
    }

    /// <summary>Cập nhật biểu mẫu (GiáoVu/Admin).</summary>
    [HttpPut("{maBieuMau}")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BieuMauResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(
        string maBieuMau,
        [FromBody] SuaBieuMauRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maBieuMau, request, cancellationToken);
        return Ok(ApiResponse<BieuMauResponse>.Ok(data, "Đã cập nhật biểu mẫu.", TraceId));
    }

    /// <summary>Xoá mềm biểu mẫu (GiáoVu/Admin).</summary>
    [HttpDelete("{maBieuMau}")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(string maBieuMau, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maBieuMau, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá biểu mẫu.", TraceId));
    }
}
