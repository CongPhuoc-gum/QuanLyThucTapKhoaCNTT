using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Đăng ký học phần theo đợt (P2.7): giáo vụ import danh sách sinh viên đăng ký
/// Học kỳ doanh nghiệp / Thực tập tốt nghiệp; sinh viên xem đăng ký của mình.
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize]
public class DangKyMonController : ControllerBase
{
    private readonly IDangKyMonService _service;

    public DangKyMonController(IDangKyMonService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách sinh viên đã đăng ký môn trong một đợt (Trưởng bộ môn/Trưởng khoa/Admin/Giáo vụ xem để đối chiếu).</summary>
    [HttpGet("dot-ojt/{maDot}/dang-ky")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DangKyMonResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSach(string maDot, [FromQuery] DangKyMonQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(maDot, query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DangKyMonResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>
    /// Import danh sách sinh viên đăng ký một học phần trong đợt. Sinh viên chưa có
    /// tài khoản được tạo tự động theo tùy chọn; dòng lỗi được báo lại riêng.
    /// </summary>
    [HttpPost("dot-ojt/{maDot}/dang-ky/import")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<ImportDangKyMonResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Import(
        string maDot,
        [FromBody] ImportDangKyMonRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.ImportAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<ImportDangKyMonResponse>.Ok(
            data,
            $"Import xong: {data.ThanhCong} thành công, {data.BoQua} bỏ qua, {data.ThatBai} lỗi.",
            TraceId));
    }

    /// <summary>Xoá mềm một đăng ký môn (Trưởng bộ môn/Admin).</summary>
    [HttpDelete("dot-ojt/{maDot}/dang-ky/{maDangKy}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(string maDot, string maDangKy, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maDot, maDangKy, cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { }, "Đã xoá đăng ký môn.", TraceId));
    }

    /// <summary>Sinh viên xem các học phần mình đã đăng ký theo từng đợt.</summary>
    [HttpGet("dang-ky-mon/cua-toi")]
    [ProducesResponseType(typeof(ApiResponse<List<DangKyCuaToiResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CuaToi(CancellationToken cancellationToken)
    {
        var data = await _service.CuaToiAsync(cancellationToken);
        return Ok(ApiResponse<List<DangKyCuaToiResponse>>.Ok(data, null, TraceId));
    }
}
