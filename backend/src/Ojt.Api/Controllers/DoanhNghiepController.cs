using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Companies;
using Ojt.Application.Companies.Dtos;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>Doanh nghiệp: tra cứu ô chọn + quản lý vòng đời (Đợt 1: ngừng hợp tác, HR tự thêm nhân viên).</summary>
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

    /// <summary>Danh sách DN kèm email liên hệ & cờ có đề xuất HR/Mentor cho gửi thư/cấp tài khoản hàng loạt.</summary>
    [HttpGet("de-gui-mail")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<DoanhNghiepDeGuiMailResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSachDeGuiMail(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachDeGuiMailAsync(cancellationToken);
        return Ok(ApiResponse<List<DoanhNghiepDeGuiMailResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Thống kê hoạt động của từng doanh nghiệp trong một đợt (giáo vụ/lãnh đạo/trưởng bộ môn).</summary>
    [HttpGet("thong-ke")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.TrungBoMon},{VaiTro.TrungKhoa},{VaiTro.LanhDaoKhoa}")]
    [ProducesResponseType(typeof(ApiResponse<ThongKeDnTheoDotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ThongKeTheoDot([FromQuery] string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.ThongKeTheoDotAsync(maDot, cancellationToken);
        return Ok(ApiResponse<ThongKeDnTheoDotResponse>.Ok(data, null, TraceId));
    }

    /// <summary>
    /// Trưởng bộ môn/Trưởng khoa/Admin ngừng hợp tác với doanh nghiệp (chặn 409 khi còn phiên đang thực tập;
    /// khóa đăng nhập toàn bộ nhân viên DN, dữ liệu cũ giữ nguyên).
    /// </summary>
    [HttpPost("{maDoanhNghiep}/ngung-hop-tac")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> NgungHopTac(string maDoanhNghiep, CancellationToken cancellationToken)
    {
        await _service.NgungHopTacAsync(maDoanhNghiep, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã ngừng hợp tác với doanh nghiệp và khóa tài khoản nhân viên DN.", TraceId));
    }

    /// <summary>
    /// HR/CaHai của đúng doanh nghiệp tự thêm nhân viên DN mới (Mentor thuần → 403; DN khác → 404).
    /// </summary>
    [HttpPost("{maDoanhNghiep}/nhan-vien")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<ThemNhanVienDnResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ThemNhanVien(
        string maDoanhNghiep,
        [FromBody] ThemNhanVienDnRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.ThemNhanVienAsync(maDoanhNghiep, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<ThemNhanVienDnResponse>.Ok(data, "Đã tạo tài khoản nhân viên doanh nghiệp.", TraceId));
    }
}
