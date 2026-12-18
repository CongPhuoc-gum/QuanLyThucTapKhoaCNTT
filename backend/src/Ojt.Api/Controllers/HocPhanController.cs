using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Api.Controllers;

/// <summary>Tra cứu học phần (Học kỳ doanh nghiệp / Thực tập tốt nghiệp) cho ô chọn khi import.</summary>
[ApiController]
[Route("api/v1/hoc-phan")]
[Authorize]
public class HocPhanController : ControllerBase
{
    private readonly IDangKyMonService _service;

    public HocPhanController(IDangKyMonService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách học phần đang hoạt động, lọc theo loại môn.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<HocPhanResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DanhSach([FromQuery] string? loaiMon, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachHocPhanAsync(loaiMon, cancellationToken);
        return Ok(ApiResponse<List<HocPhanResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Xem trước đồng bộ trực tiếp từ trang QLDT (chưa ghi dữ liệu).</summary>
    [HttpPost("dong-bo-qltd/xem-truoc")]
    [ProducesResponseType(typeof(ApiResponse<DongBoQldtPreviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> XemTruocDongBoQldt(CancellationToken cancellationToken)
    {
        var data = await _service.XemTruocDongBoQldtAsync(cancellationToken);
        return Ok(ApiResponse<DongBoQldtPreviewResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Áp dụng đồng bộ QLDT đã xem trước (cập nhật theo mã QLDT như import Excel).</summary>
    [HttpPost("dong-bo-qltd/ap-dung")]
    [ProducesResponseType(typeof(ApiResponse<ImportQldtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApDungDongBoQldt([FromBody] ImportQldtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ImportQldtAsync(request, cancellationToken);
        return Ok(ApiResponse<ImportQldtResponse>.Ok(data, "Đã áp dụng đồng bộ từ QLDT.", TraceId));
    }

    /// <summary>Import danh mục lớp học phần xuất từ QLDT (cập nhật ngày hiệu lực theo mã QLDT).</summary>
    [HttpPost("import-qltd")]
    [ProducesResponseType(typeof(ApiResponse<ImportQldtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ImportQldt([FromBody] ImportQldtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ImportQldtAsync(request, cancellationToken);
        return Ok(ApiResponse<ImportQldtResponse>.Ok(data, "Đã import danh mục học phần từ QLDT.", TraceId));
    }
}
