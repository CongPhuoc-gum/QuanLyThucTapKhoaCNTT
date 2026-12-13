using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>Đơn SV (Đợt 2B): đổi chỗ / làm thêm DN thứ 2 — SV tạo, Trưởng bộ môn/Trưởng khoa/Admin duyệt.</summary>
[ApiController]
[Route("api/v1/don-sv")]
[Authorize]
public class DonSvController : ControllerBase
{
    private readonly IDonSvService _service;

    public DonSvController(IDonSvService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Sinh viên nộp đơn (dữ liệu lấy từ tài khoản đăng nhập).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<DonSvResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoDonSvRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DonSvResponse>.Ok(data, "Đã gửi đơn, chờ Trưởng bộ môn/Trưởng khoa duyệt.", TraceId));
    }

    /// <summary>Danh sách đơn (SV chỉ thấy đơn của mình; TBM/Trưởng khoa/Admin/Giáo vụ thấy tất cả).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DonSvResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSach([FromQuery] DonSvQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DonSvResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một đơn (SV xem đơn người khác → 404).</summary>
    [HttpGet("{maDon}")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<DonSvResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDon, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDon, cancellationToken);
        return Ok(ApiResponse<DonSvResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Trưởng bộ môn/Trưởng khoa/Admin duyệt đơn (tạo hồ sơ + phiên mới, trừ slot tin đích).</summary>
    [HttpPost("{maDon}/duyet")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DonSvResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Duyet(string maDon, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetAsync(maDon, cancellationToken);
        return Ok(ApiResponse<DonSvResponse>.Ok(
            data,
            data.ThongBaoKetQua ?? "Đã duyệt đơn SV.",
            TraceId));
    }

    /// <summary>Trưởng bộ môn/Trưởng khoa/Admin từ chối đơn kèm lý do.</summary>
    [HttpPost("{maDon}/tu-choi")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DonSvResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TuChoi(
        string maDon,
        [FromBody] TuChoiDonSvRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.TuChoiAsync(maDon, request, cancellationToken);
        return Ok(ApiResponse<DonSvResponse>.Ok(data, "Đã từ chối đơn SV.", TraceId));
    }
}
