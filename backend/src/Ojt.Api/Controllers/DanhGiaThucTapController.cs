using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Doanh nghiệp (mentor) chấm điểm quá trình thực tập theo rubric loại DN (P4.2).
/// Giáo vụ/Admin xác nhận hoặc xoá phiếu khi cần.
/// </summary>
[ApiController]
[Route("api/v1/danh-gia-thuc-tap")]
[Authorize]
public class DanhGiaThucTapController : ControllerBase
{
    private readonly IDanhGiaThucTapService _service;

    public DanhGiaThucTapController(IDanhGiaThucTapService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách phiếu doanh nghiệp chấm (DataScope theo doanh nghiệp/giảng viên/sinh viên).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DanhGiaThucTapResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DanhGiaQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DanhGiaThucTapResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một phiếu doanh nghiệp chấm.</summary>
    [HttpGet("{maDanhGia}")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaThucTapResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDanhGia, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDanhGia, cancellationToken);
        return Ok(ApiResponse<DanhGiaThucTapResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Mentor chấm điểm lần đầu cho một phiên thực tập (mỗi phiên chỉ một phiếu).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaThucTapResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cham([FromBody] ChamDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ChamAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DanhGiaThucTapResponse>.Ok(data, "Chấm điểm thực tập thành công.", TraceId));
    }

    /// <summary>Mentor sửa điểm đã chấm (chưa xác nhận, điểm chưa khóa).</summary>
    [HttpPut("{maDanhGia}")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaThucTapResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maDanhGia, [FromBody] SuaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maDanhGia, request, cancellationToken);
        return Ok(ApiResponse<DanhGiaThucTapResponse>.Ok(data, "Đã cập nhật điểm thực tập.", TraceId));
    }

    /// <summary>Giáo vụ/Admin xác nhận hoặc bỏ xác nhận phiếu doanh nghiệp.</summary>
    [HttpPatch("{maDanhGia}/xac-nhan")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaThucTapResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> XacNhan(string maDanhGia, [FromBody] XacNhanDanhGiaRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.XacNhanAsync(maDanhGia, request, cancellationToken);
        return Ok(ApiResponse<DanhGiaThucTapResponse>.Ok(
            data,
            request.XacNhan ? "Đã xác nhận phiếu doanh nghiệp." : "Đã bỏ xác nhận phiếu doanh nghiệp.",
            TraceId));
    }

    /// <summary>Giáo vụ/Admin xoá mềm phiếu doanh nghiệp (chưa xác nhận, điểm chưa khóa).</summary>
    [HttpDelete("{maDanhGia}")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maDanhGia, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maDanhGia, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá phiếu doanh nghiệp chấm.", TraceId));
    }
}
