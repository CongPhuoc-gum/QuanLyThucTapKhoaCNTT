using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>Feedback doanh nghiệp của SV đã hoàn thành phiên chính + uy tín DN (Đợt 3B).</summary>
[ApiController]
[Route("api/v1/feedback-dn")]
[Authorize]
public class FeedbackDnController : ControllerBase
{
    private readonly IFeedbackDnService _service;

    public FeedbackDnController(IFeedbackDnService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Sinh viên feedback phiên chính đã hoàn thành của mình (mỗi phiên 1 lần).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<FeedbackDnResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoFeedbackDnRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<FeedbackDnResponse>.Ok(data, "Đã gửi feedback cho doanh nghiệp.", TraceId));
    }

    /// <summary>Danh sách feedback của chính sinh viên đang đăng nhập.</summary>
    [HttpGet("cua-toi")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<List<FeedbackDnResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CuaToi(CancellationToken cancellationToken)
    {
        var data = await _service.CuaToiAsync(cancellationToken);
        return Ok(ApiResponse<List<FeedbackDnResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Uy tín doanh nghiệp: tổng lượt + điểm TB + 20 feedback mới nhất.</summary>
    [HttpGet("doanh-nghiep/{maDoanhNghiep}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<UyTinDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UyTin(string maDoanhNghiep, CancellationToken cancellationToken)
    {
        var data = await _service.UyTinCuaDoanhNghiepAsync(maDoanhNghiep, cancellationToken);
        return Ok(ApiResponse<UyTinDoanhNghiepResponse>.Ok(data, null, TraceId));
    }
}
