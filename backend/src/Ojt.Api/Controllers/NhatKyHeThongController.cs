using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Audit;
using Ojt.Application.Audit.Dtos;
using Ojt.Application.Common;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Tra cứu nhật ký hệ thống (P5.2) — chỉ Admin/Giáo vụ.
/// </summary>
[ApiController]
[Route("api/v1/nhat-ky-he-thong")]
[Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu}")]
public class NhatKyHeThongController : ControllerBase
{
    private readonly INhatKyHeThongService _service;

    public NhatKyHeThongController(INhatKyHeThongService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách nhật ký (lọc theo bảng, hành động, người dùng, thời gian, từ khoá).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NhatKyHeThongResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DanhSach([FromQuery] NhatKyHeThongQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<NhatKyHeThongResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một bản ghi nhật ký (kèm giá trị cũ/mới dạng JSON).</summary>
    [HttpGet("{maNhatKy}")]
    [ProducesResponseType(typeof(ApiResponse<NhatKyHeThongResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maNhatKy, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maNhatKy, cancellationToken);
        return Ok(ApiResponse<NhatKyHeThongResponse>.Ok(data, null, TraceId));
    }
}
