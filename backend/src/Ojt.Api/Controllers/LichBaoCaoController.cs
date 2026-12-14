using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Lịch nộp báo cáo theo đợt (P3.4 + Đợt 2A): Trưởng bộ môn/Admin cấu hình mốc chung,
/// GVHD tự tạo lịch riêng cho nhóm mình (không muộn hơn mốc chung).
/// </summary>
[ApiController]
[Route("api/v1/lich-bao-cao")]
[Authorize]
public class LichBaoCaoController : ControllerBase
{
    private readonly ILichBaoCaoService _service;

    public LichBaoCaoController(ILichBaoCaoService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách lịch nộp báo cáo (lọc theo đợt, loại, trạng thái khóa).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LichBaoCaoResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] LichBaoCaoQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<LichBaoCaoResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một lịch nộp báo cáo.</summary>
    [HttpGet("{maLich}")]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maLich, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maLich, cancellationToken);
        return Ok(ApiResponse<LichBaoCaoResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin tạo mốc chung cho một đợt (mỗi đợt một mốc chung cho mỗi loại).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoLichBaoCaoRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<LichBaoCaoResponse>.Ok(data, "Tạo lịch nộp báo cáo thành công.", TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin cập nhật lịch nộp (chỉ khi lịch chưa khóa).</summary>
    [HttpPut("{maLich}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maLich, [FromBody] SuaLichBaoCaoRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maLich, request, cancellationToken);
        return Ok(ApiResponse<LichBaoCaoResponse>.Ok(data, "Cập nhật lịch nộp báo cáo thành công.", TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin khóa hoặc mở khóa lịch nộp; khóa sẽ chuyển bài nộp muộn sang trạng thái Khoa.</summary>
    [HttpPatch("{maLich}/khoa")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DoiKhoa(string maLich, [FromBody] DoiKhoaLichBaoCaoRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DoiKhoaAsync(maLich, request, cancellationToken);
        return Ok(ApiResponse<LichBaoCaoResponse>.Ok(
            data,
            request.DaKhoa ? "Đã khóa lịch nộp." : "Đã mở khóa lịch nộp.",
            TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin xoá mềm lịch nộp (chỉ khi chưa có bài nộp và chưa khóa).</summary>
    [HttpDelete("{maLich}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maLich, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maLich, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá lịch nộp báo cáo.", TraceId));
    }

    /// <summary>
    /// GVHD tạo lịch riêng cho nhóm của mình — ma_giang_vien tự lấy từ hồ sơ GV đăng nhập (không nhận từ client);
    /// hạn nộp không được muộn hơn mốc chung cùng loại trong đợt (422 nếu muộn hơn).
    /// </summary>
    [HttpPost("ca-nhan")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaoCaNhan([FromBody] TaoLichCaNhanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoCaNhanAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<LichBaoCaoResponse>.Ok(data, "Đã tạo lịch riêng cho nhóm của bạn.", TraceId));
    }

    /// <summary>GVHD sửa lịch RIÊNG của mình (hạn không được muộn hơn mốc chung → 422).</summary>
    [HttpPut("ca-nhan/{maLich}")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<LichBaoCaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaCaNhan(
        string maLich,
        [FromBody] SuaLichBaoCaoRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.SuaCaNhanAsync(maLich, request, cancellationToken);
        return Ok(ApiResponse<LichBaoCaoResponse>.Ok(data, "Đã cập nhật lịch riêng.", TraceId));
    }

    /// <summary>GVHD xoá mềm lịch RIÊNG của mình.</summary>
    [HttpDelete("ca-nhan/{maLich}")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> XoaCaNhan(string maLich, CancellationToken cancellationToken)
    {
        await _service.XoaCaNhanAsync(maLich, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá lịch riêng.", TraceId));
    }
}
