using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Notifications;
using Ojt.Application.Notifications.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Thông báo trong ứng dụng (P5.1): người dùng xem/đánh dấu đã đọc/xoá thông báo của mình;
/// giáo vụ/admin gửi thông báo thủ công và chạy job nhắc hạn nộp.
/// </summary>
[ApiController]
[Route("api/v1/thong-bao")]
[Authorize]
public class ThongBaoController : ControllerBase
{
    private readonly IThongBaoService _service;
    private readonly INhacHanNopService _nhacHanNop;

    public ThongBaoController(IThongBaoService service, INhacHanNopService nhacHanNop)
    {
        _service = service;
        _nhacHanNop = nhacHanNop;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách thông báo của chính người dùng đang đăng nhập.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ThongBaoResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DanhSach([FromQuery] ThongBaoQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ThongBaoResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Đếm số thông báo chưa đọc (dùng cho badge).</summary>
    [HttpGet("so-chua-doc")]
    [ProducesResponseType(typeof(ApiResponse<SoChuaDocResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DemChuaDoc(CancellationToken cancellationToken)
    {
        var data = await _service.DemChuaDocAsync(cancellationToken);
        return Ok(ApiResponse<SoChuaDocResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một thông báo của chính người dùng.</summary>
    [HttpGet("{maThongBao}")]
    [ProducesResponseType(typeof(ApiResponse<ThongBaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maThongBao, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maThongBao, cancellationToken);
        return Ok(ApiResponse<ThongBaoResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Đánh dấu một thông báo là đã đọc.</summary>
    [HttpPatch("{maThongBao}/da-doc")]
    [ProducesResponseType(typeof(ApiResponse<ThongBaoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhDauDaDoc(string maThongBao, CancellationToken cancellationToken)
    {
        var data = await _service.DanhDauDaDocAsync(maThongBao, cancellationToken);
        return Ok(ApiResponse<ThongBaoResponse>.Ok(data, "Đã đánh dấu đã đọc.", TraceId));
    }

    /// <summary>Đánh dấu tất cả thông báo của người dùng là đã đọc.</summary>
    [HttpPatch("da-doc-tat-ca")]
    [ProducesResponseType(typeof(ApiResponse<SoChuaDocResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhDauTatCa(CancellationToken cancellationToken)
    {
        var soLuong = await _service.DanhDauTatCaDaDocAsync(cancellationToken);
        return Ok(ApiResponse<SoChuaDocResponse>.Ok(
            new SoChuaDocResponse { SoChuaDoc = 0 },
            $"Đã đánh dấu {soLuong} thông báo là đã đọc.",
            TraceId));
    }

    /// <summary>Gửi thông báo thủ công: Giáo vụ/Admin theo người/vai trò; Trưởng bộ môn/Giảng viên triển khai theo đợt/phạm vi của mình.</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin},{VaiTro.TrungBoMon},{VaiTro.TrungKhoa},{VaiTro.LanhDaoKhoa},{VaiTro.GiangVien}")]
    [ProducesResponseType(typeof(ApiResponse<GuiThongBaoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Gui([FromBody] GuiThongBaoRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.GuiAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<GuiThongBaoResponse>.Ok(data, $"Đã gửi thông báo cho {data.SoNguoiNhan} người.", TraceId));
    }

    /// <summary>Chạy job nhắc hạn nộp báo cáo trước 3 ngày (giáo vụ/admin).</summary>
    [HttpPost("nhac-han-nop")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<NhacHanNopResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> NhacHanNop(CancellationToken cancellationToken)
    {
        var data = await _nhacHanNop.ChayAsync(cancellationToken);
        return Ok(ApiResponse<NhacHanNopResponse>.Ok(
            data,
            $"Có {data.SoLichSapHetHan} lịch sắp hết hạn, đã gửi {data.SoThongBaoDaGui} thông báo.",
            TraceId));
    }

    /// <summary>Xoá mềm một thông báo của chính người dùng.</summary>
    [HttpDelete("{maThongBao}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(string maThongBao, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maThongBao, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá thông báo.", TraceId));
    }
}
