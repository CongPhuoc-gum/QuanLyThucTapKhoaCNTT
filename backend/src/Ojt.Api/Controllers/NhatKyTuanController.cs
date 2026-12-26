using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Nhật ký thực tập tuần: sinh viên nộp, mentor doanh nghiệp duyệt trước, giảng viên hướng dẫn
/// đánh giá tổng hợp hoặc duyệt thay khi mentor quá hạn (P3.2 – P3.3).
/// </summary>
[ApiController]
[Route("api/v1/nhat-ky-tuan")]
[Authorize]
public class NhatKyTuanController : ControllerBase
{
    private readonly INhatKyTuanService _service;

    public NhatKyTuanController(INhatKyTuanService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách nhật ký tuần (đã áp DataScope: SV, GVHD, mentor, quản lý).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<NhatKyTuanResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] NhatKyTuanQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<NhatKyTuanResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một nhật ký tuần.</summary>
    [HttpGet("{maNhatKy}")]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maNhatKy, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maNhatKy, cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên tải lên file đính kèm nhật ký tuần chưa duyệt (ảnh/PDF tối đa 4MB, multipart).</summary>
    [HttpPost("{maNhatKy}/file")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadFile(string maNhatKy, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("Chưa chọn file tải lên.", null, TraceId));

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var data = await _service.UploadFileAsync(maNhatKy, file.FileName, file.ContentType, ms.ToArray(), cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(data, "Đã tải lên file đính kèm nhật ký.", TraceId));
    }

    /// <summary>Xem/tải file đính kèm nhật ký (đúng DataScope xem chi tiết nhật ký).</summary>
    [HttpGet("{maNhatKy}/file")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TaiFile(string maNhatKy, CancellationToken cancellationToken)
    {
        var file = await _service.LayFileAsync(maNhatKy, cancellationToken);
        return File(file.DuLieu, file.ContentType, file.TenFile);
    }

    /// <summary>Sinh viên nộp nhật ký tuần (mỗi tuần một bản).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoNhatKyTuanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<NhatKyTuanResponse>.Ok(data, "Nộp nhật ký tuần thành công.", TraceId));
    }

    /// <summary>Sinh viên sửa nhật ký chưa duyệt (hoặc bị trả về) — sau khi sửa sẽ quay về chờ duyệt.</summary>
    [HttpPut("{maNhatKy}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maNhatKy, [FromBody] SuaNhatKyTuanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maNhatKy, request, cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(data, "Cập nhật nhật ký tuần thành công.", TraceId));
    }

    /// <summary>Sinh viên xoá nhật ký chưa duyệt.</summary>
    [HttpDelete("{maNhatKy}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maNhatKy, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maNhatKy, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá nhật ký tuần.", TraceId));
    }

    /// <summary>Mentor tại doanh nghiệp duyệt hoặc trả lại nhật ký kèm điểm đánh giá.</summary>
    [HttpPatch("{maNhatKy}/duyet")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Duyet(string maNhatKy, [FromBody] DuyetNhatKyRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetAsync(maNhatKy, request, cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(
            data,
            request.Duyet ? "Đã duyệt nhật ký tuần." : "Đã trả lại nhật ký tuần.",
            TraceId));
    }

    /// <summary>Giảng viên hướng dẫn duyệt thay sau 7 ngày mentor chưa duyệt.</summary>
    [HttpPatch("{maNhatKy}/duyet-thay")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DuyetThay(string maNhatKy, [FromBody] DuyetThayNhatKyRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetThayAsync(maNhatKy, request, cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(data, "Đã duyệt thay nhật ký tuần.", TraceId));
    }

    /// <summary>Giảng viên hướng dẫn đánh giá tổng hợp sau khi mentor đã duyệt.</summary>
    [HttpPatch("{maNhatKy}/danh-gia")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<NhatKyTuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DanhGia(string maNhatKy, [FromBody] DanhGiaGiangVienRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DanhGiaAsync(maNhatKy, request, cancellationToken);
        return Ok(ApiResponse<NhatKyTuanResponse>.Ok(data, "Đã đánh giá nhật ký tuần.", TraceId));
    }
}
