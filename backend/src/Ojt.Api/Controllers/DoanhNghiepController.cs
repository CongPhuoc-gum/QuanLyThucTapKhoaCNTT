using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;

namespace Ojt.Api.Controllers;

/// <summary>Tra cứu doanh nghiệp cho các ô chọn (tạo phiên thực tập, import Excel).</summary>
[ApiController]
[Route("api/v1/doanh-nghiep")]
[Authorize]
public class DoanhNghiepController : ControllerBase
{
    private readonly IDoanhNghiepService _service;

    public DoanhNghiepController(IDoanhNghiepService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách doanh nghiệp đang hoạt động, lọc theo tên hoặc mã số thuế.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<DoanhNghiepLookupResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] string? tuKhoa, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(tuKhoa, cancellationToken);
        return Ok(ApiResponse<List<DoanhNghiepLookupResponse>>.Ok(data, null, TraceId));
    }
}
