using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Điểm tổng kết P4.4–P4.6: giảng viên phụ trách chốt/ghi đè điểm (bắt buộc lý do),
/// giáo vụ/Admin khóa – công bố, sinh viên xem điểm sau khi khóa, dashboard và xuất CSV.
/// </summary>
[ApiController]
[Route("api/v1/diem-tong-ket")]
[Authorize]
public class DiemTongKetController : ControllerBase
{
    private readonly IDiemTongKetService _service;

    public DiemTongKetController(IDiemTongKetService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Bảng điểm tổng kết (DataScope; sinh viên chỉ thấy điểm đã khóa).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DiemTongKetResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DiemTongKetQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DiemTongKetResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên xem điểm của mình (chỉ trả về khi điểm đã được khóa/công bố).</summary>
    [HttpGet("cua-toi")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CuaToi([FromQuery] string? maDot, CancellationToken cancellationToken)
    {
        var data = await _service.CuaToiAsync(maDot, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Dashboard điểm của một đợt: tiến độ chốt/khóa, điểm trung bình, xếp loại, theo doanh nghiệp.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardDiemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Dashboard([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DashboardAsync(query.MaDot, cancellationToken);
        return Ok(ApiResponse<DashboardDiemResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xuất bảng điểm của đợt ra CSV (UTF-8 BOM để mở bằng Excel).</summary>
    [HttpGet("xuat-csv")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> XuatCsv([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var kq = await _service.XuatCsvAsync(query.MaDot, cancellationToken);
        return File(kq.NoiDung, kq.ContentType, kq.TenFile);
    }

    /// <summary>Chi tiết một bản ghi điểm tổng kết.</summary>
    [HttpGet("{maDiem}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDiem, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDiem, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Giảng viên phụ trách chốt điểm tổng kết cho một phiên (cần đủ 2 phiếu đã chấm).</summary>
    [HttpPost("chot")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Chot([FromBody] ChotDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ChotAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DiemTongKetResponse>.Ok(data, "Đã chốt điểm tổng kết.", TraceId));
    }

    /// <summary>Giảng viên ghi đè điểm tổng kết (bắt buộc lý do) — audit GHI_DE.</summary>
    [HttpPatch("{maDiem}/dieu-chinh")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DieuChinh(string maDiem, [FromBody] DieuChinhDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DieuChinhAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã cập nhật điều chỉnh điểm.", TraceId));
    }

    /// <summary>Giáo vụ/Admin khóa (công bố) điểm tổng kết — audit KHOA_DIEM.</summary>
    [HttpPatch("{maDiem}/khoa")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Khoa(string maDiem, [FromBody] KhoaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.KhoaAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã khóa/công bố điểm.", TraceId));
    }

    /// <summary>Giáo vụ/Admin mở khóa điểm (để sửa/chốt lại) — audit MO_HAN.</summary>
    [HttpPatch("{maDiem}/mo-khoa")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> MoKhoa(string maDiem, [FromBody] KhoaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.MoKhoaAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã mở khóa điểm.", TraceId));
    }
}
