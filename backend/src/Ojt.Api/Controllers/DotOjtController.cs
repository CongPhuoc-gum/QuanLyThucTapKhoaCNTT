using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Đợt thực tập tốt nghiệp (P2.1).
/// Mọi vai trò đã đăng nhập đều xem được; chỉ Giáo vụ / Admin được tạo và sửa.
/// </summary>
[ApiController]
[Route("api/v1/dot-ojt")]
[Authorize]
public class DotOjtController : ControllerBase
{
    private readonly IDotOjtService _service;

    public DotOjtController(IDotOjtService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách đợt thực tập có phân trang, lọc theo trạng thái / năm học / từ khóa.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DotOjtResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DotOjtQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DotOjtResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một đợt thực tập.</summary>
    [HttpGet("{maDot}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDot, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Tạo đợt thực tập mới (Giáo vụ / Admin).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoDotOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DotOjtResponse>.Ok(data, "Tạo đợt thực tập thành công.", TraceId));
    }

    /// <summary>Cập nhật đợt thực tập (Giáo vụ / Admin).</summary>
    [HttpPut("{maDot}")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sua(string maDot, [FromBody] SuaDotOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, "Cập nhật đợt thực tập thành công.", TraceId));
    }

    /// <summary>Đổi trạng thái đợt: ChuanBi → DangDienRa → DaKetThuc → DaKhoa.</summary>
    [HttpPatch("{maDot}/trang-thai")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DoiTrangThai(string maDot, [FromBody] DoiTrangThaiDotRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DoiTrangThaiAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, "Đã đổi trạng thái đợt thực tập.", TraceId));
    }

    /// <summary>Xoá mềm đợt thực tập (chỉ khi đang Chuẩn bị và chưa có bài tuyển dụng).</summary>
    [HttpDelete("{maDot}")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maDot, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maDot, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá đợt thực tập.", TraceId));
    }
}
