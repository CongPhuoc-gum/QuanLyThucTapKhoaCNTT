using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Gửi thư cho doanh nghiệp (2 kênh: HeThong qua SMTP hệ thống, MailCaNhan qua mailto: của người gửi —
/// backend chỉ ghi lịch sử DaMoSoanMail cho kênh MailCaNhan, không khẳng định đã gửi thật).
/// </summary>
[ApiController]
[Route("api/v1/thu-doanh-nghiep")]
[Authorize]
public class ThuDoanhNghiepController : ControllerBase
{
    private readonly IThuDoanhNghiepService _service;

    public ThuDoanhNghiepController(IThuDoanhNghiepService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Các mẫu thư đã render theo tên DN/người gửi để điền sẵn vào form.</summary>
    [HttpGet("mau")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<MauThuTheoDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LayMau([FromQuery] string maDoanhNghiep, CancellationToken cancellationToken)
    {
        var data = await _service.LayMauAsync(maDoanhNghiep, cancellationToken);
        return Ok(ApiResponse<MauThuTheoDoanhNghiepResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Gửi thư (ghi lịch sử mọi trường hợp đã qua validate, kể cả SMTP tắt/lỗi).</summary>
    [HttpPost("gui")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<GuiThuDoanhNghiepResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Gui([FromBody] GuiThuDoanhNghiepRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.GuiAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<GuiThuDoanhNghiepResponse>.Ok(data, "Đã ghi nhận lần gửi thư.", TraceId));
    }

    /// <summary>Gửi cùng mẫu thư cho nhiều doanh nghiệp đã tick chọn (mỗi DN tự render riêng).</summary>
    [HttpPost("gui-hang-loat")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<GuiHangLoatThuDoanhNghiepResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GuiHangLoat([FromBody] GuiHangLoatThuDoanhNghiepRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.GuiHangLoatAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<GuiHangLoatThuDoanhNghiepResponse>.Ok(
                data, $"Đã xử lý {data.TongSo} doanh nghiệp: {data.SoThanhCong} thành công, {data.SoLoi} lỗi.", TraceId));
    }

    /// <summary>Lịch sử thư của doanh nghiệp (50 bản ghi mới nhất).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<LichSuThuDnResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> LichSu([FromQuery] string maDoanhNghiep, CancellationToken cancellationToken)
    {
        var data = await _service.LichSuAsync(maDoanhNghiep, cancellationToken);
        return Ok(ApiResponse<List<LichSuThuDnResponse>>.Ok(data, null, TraceId));
    }
}
