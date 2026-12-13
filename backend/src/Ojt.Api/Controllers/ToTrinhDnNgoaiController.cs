using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Tờ trình doanh nghiệp ngoài liên kết: sinh viên khai biểu mẫu, giáo vụ kiểm tra và duyệt;
/// duyệt xong có thể gắn hoặc tạo doanh nghiệp trong hệ thống (P3.6).
/// </summary>
[ApiController]
[Route("api/v1/to-trinh-dn-ngoai")]
[Authorize]
public class ToTrinhDnNgoaiController : ControllerBase
{
    private readonly IToTrinhDnNgoaiService _service;

    public ToTrinhDnNgoaiController(IToTrinhDnNgoaiService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách tờ trình (sinh viên chỉ thấy tờ trình của mình).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ToTrinhDnNgoaiResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] ToTrinhDnNgoaiQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ToTrinhDnNgoaiResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một tờ trình.</summary>
    [HttpGet("{maToTrinh}")]
    [ProducesResponseType(typeof(ApiResponse<ToTrinhDnNgoaiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maToTrinh, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maToTrinh, cancellationToken);
        return Ok(ApiResponse<ToTrinhDnNgoaiResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên nộp tờ trình doanh nghiệp ngoài (một tờ trình/đợt, trừ tờ trình bị từ chối).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<ToTrinhDnNgoaiResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoToTrinhDnNgoaiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<ToTrinhDnNgoaiResponse>.Ok(data, "Nộp tờ trình doanh nghiệp ngoài thành công.", TraceId));
    }

    /// <summary>Sinh viên sửa tờ trình đang chờ duyệt.</summary>
    [HttpPut("{maToTrinh}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<ToTrinhDnNgoaiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maToTrinh, [FromBody] SuaToTrinhDnNgoaiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maToTrinh, request, cancellationToken);
        return Ok(ApiResponse<ToTrinhDnNgoaiResponse>.Ok(data, "Cập nhật tờ trình thành công.", TraceId));
    }

    /// <summary>Sinh viên xoá tờ trình đang chờ duyệt.</summary>
    [HttpDelete("{maToTrinh}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maToTrinh, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maToTrinh, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá tờ trình.", TraceId));
    }

    /// <summary>Trưởng bộ môn / Trưởng khoa / Admin duyệt / từ chối tờ trình; duyệt sẽ gắn hoặc tạo doanh nghiệp.</summary>
    [HttpPatch("{maToTrinh}/duyet")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<ToTrinhDnNgoaiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Duyet(string maToTrinh, [FromBody] DuyetToTrinhRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetAsync(maToTrinh, request, cancellationToken);
        return Ok(ApiResponse<ToTrinhDnNgoaiResponse>.Ok(
            data,
            request.Duyet ? "Đã duyệt tờ trình doanh nghiệp ngoài." : "Đã từ chối tờ trình.",
            TraceId));
    }
}
