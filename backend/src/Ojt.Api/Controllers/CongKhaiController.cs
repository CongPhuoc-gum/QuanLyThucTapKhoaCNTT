using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Public;

namespace Ojt.Api.Controllers;

/// <summary>
/// Dữ liệu công khai cho trang chủ (không cần đăng nhập).
/// Chỉ đọc thông tin đã công bố: đợt đang mở, bài tuyển dụng đã duyệt, số liệu tổng quan.
/// </summary>
[ApiController]
[Route("api/v1/cong-khai")]
[AllowAnonymous]
public class CongKhaiController : ControllerBase
{
    private readonly ICongKhaiService _service;

    public CongKhaiController(ICongKhaiService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Số liệu tổng quan hiển thị trên trang chủ.</summary>
    [HttpGet("tong-quan")]
    [ProducesResponseType(typeof(ApiResponse<TongQuanCongKhaiResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> TongQuan(CancellationToken cancellationToken)
    {
        var data = await _service.TongQuanAsync(cancellationToken);
        return Ok(ApiResponse<TongQuanCongKhaiResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Danh sách đợt thực tập đang mở hoặc đang diễn ra.</summary>
    [HttpGet("dot-ojt")]
    [ProducesResponseType(typeof(ApiResponse<List<DotOjtCongKhaiResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DotOjt([FromQuery] int limit = 6, CancellationToken cancellationToken = default)
    {
        var data = await _service.DotDangMoAsync(limit, cancellationToken);
        return Ok(ApiResponse<List<DotOjtCongKhaiResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Danh sách bài tuyển dụng đã duyệt, còn chỉ tiêu và còn hạn nộp.</summary>
    [HttpGet("bai-tuyen-dung")]
    [ProducesResponseType(typeof(ApiResponse<List<BaiTuyenDungCongKhaiResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> BaiTuyenDung([FromQuery] int limit = 6, CancellationToken cancellationToken = default)
    {
        var data = await _service.BaiTuyenDungAsync(limit, cancellationToken);
        return Ok(ApiResponse<List<BaiTuyenDungCongKhaiResponse>>.Ok(data, null, TraceId));
    }
}
