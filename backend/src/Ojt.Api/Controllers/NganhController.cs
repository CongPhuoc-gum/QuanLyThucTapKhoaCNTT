using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;

namespace Ojt.Api.Controllers;

/// <summary>Danh mục ngành đào tạo của trường (DN đăng tin theo ngành, SV chọn ngành, lọc bảng tin).</summary>
[ApiController]
[Route("api/v1/nganh")]
[Authorize]
public class NganhController : ControllerBase
{
    private readonly INganhService _service;

    public NganhController(INganhService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách ngành đào tạo đang hoạt động, sắp xếp theo thứ tự hiển thị.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<NganhResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<NganhResponse>>.Ok(data, null, TraceId));
    }
}
