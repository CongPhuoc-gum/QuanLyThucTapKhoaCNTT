using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Bài nộp theo lịch báo cáo: sinh viên nộp nhiều phiên bản, kiểm tra hạn nộp và trạng thái khóa,
/// giảng viên/mentor xem và chấm điểm (P3.5).
/// </summary>
[ApiController]
[Route("api/v1/bai-nop")]
[Authorize]
public class BaiNopController : ControllerBase
{
    private readonly IBaiNopService _service;

    public BaiNopController(IBaiNopService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách bài nộp (đã áp DataScope theo vai trò; lãnh đạo không xem bài nộp).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BaiNopResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSach([FromQuery] BaiNopQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<BaiNopResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một bài nộp (lãnh đạo không xem bài nộp).</summary>
    [HttpGet("{maBaiNop}")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BaiNopResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maBaiNop, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maBaiNop, cancellationToken);
        return Ok(ApiResponse<BaiNopResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên nộp bài; mỗi lần nộp tạo một phiên bản mới và là bản hiện tại.</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<BaiNopResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Nop([FromBody] TaoBaiNopRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.NopAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BaiNopResponse>.Ok(
                data,
                data.PhienBan > 1 ? $"Đã nộp lại (phiên bản {data.PhienBan})." : "Nộp bài thành công.",
                TraceId));
    }

    /// <summary>Tải file thật kèm bài nộp vừa tạo (multipart, chỉ SV chủ bài nộp).</summary>
    [HttpPost("{maBaiNop}/file")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<BaiNopResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadFile(string maBaiNop, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("Chưa chọn file tải lên.", null, TraceId));

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var data = await _service.UploadFileAsync(maBaiNop, file.FileName, file.ContentType, ms.ToArray(), cancellationToken);
        return Ok(ApiResponse<BaiNopResponse>.Ok(data, "Đã tải lên file bài nộp.", TraceId));
    }

    /// <summary>Tải xuống file bài nộp (DataScope như xem chi tiết; lãnh đạo không xem bài nộp).</summary>
    [HttpGet("{maBaiNop}/file")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TaiFile(string maBaiNop, CancellationToken cancellationToken)
    {
        var file = await _service.LayFileAsync(maBaiNop, cancellationToken);
        return File(file.DuLieu, file.ContentType, file.TenFile);
    }

    /// <summary>Giảng viên/mentor chấm điểm bài nộp (0–10) và nhận xét.</summary>
    [HttpPatch("{maBaiNop}/cham")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.NhanVienDN}")]
    [ProducesResponseType(typeof(ApiResponse<BaiNopResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cham(string maBaiNop, [FromBody] ChamBaiNopRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ChamAsync(maBaiNop, request, cancellationToken);
        return Ok(ApiResponse<BaiNopResponse>.Ok(data, "Đã lưu điểm bài nộp.", TraceId));
    }

    /// <summary>Sinh viên xoá phiên bản đang hiệu lực (hệ thống khôi phục bản trước nếu có).</summary>
    [HttpDelete("{maBaiNop}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maBaiNop, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maBaiNop, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá bài nộp.", TraceId));
    }
}
