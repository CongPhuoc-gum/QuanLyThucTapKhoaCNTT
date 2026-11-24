using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Giảng viên hướng dẫn chấm điểm sản phẩm/báo cáo theo rubric loại GV (P4.3).
/// Giáo vụ/Admin xác nhận hoặc xoá phiếu khi cần.
/// </summary>
[ApiController]
[Route("api/v1/danh-gia-san-pham")]
[Authorize]
public class DanhGiaSanPhamController : ControllerBase
{
    private readonly IDanhGiaSanPhamService _service;

    public DanhGiaSanPhamController(IDanhGiaSanPhamService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách phiếu giảng viên chấm (DataScope theo giảng viên/doanh nghiệp/sinh viên).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DanhGiaSanPhamResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DanhGiaQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DanhGiaSanPhamResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một phiếu giảng viên chấm.</summary>
    [HttpGet("{maDanhGia}")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaSanPhamResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDanhGia, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDanhGia, cancellationToken);
        return Ok(ApiResponse<DanhGiaSanPhamResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Giảng viên phụ trách chấm điểm lần đầu cho một phiên thực tập.</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaSanPhamResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cham([FromBody] ChamDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ChamAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DanhGiaSanPhamResponse>.Ok(data, "Chấm điểm sản phẩm thành công.", TraceId));
    }

    /// <summary>Giảng viên sửa điểm đã chấm (chưa xác nhận, điểm chưa khóa).</summary>
    [HttpPut("{maDanhGia}")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaSanPhamResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maDanhGia, [FromBody] SuaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maDanhGia, request, cancellationToken);
        return Ok(ApiResponse<DanhGiaSanPhamResponse>.Ok(data, "Đã cập nhật điểm sản phẩm.", TraceId));
    }

    /// <summary>Giáo vụ/Admin xác nhận hoặc bỏ xác nhận phiếu giảng viên.</summary>
    [HttpPatch("{maDanhGia}/xac-nhan")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DanhGiaSanPhamResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> XacNhan(string maDanhGia, [FromBody] XacNhanDanhGiaRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.XacNhanAsync(maDanhGia, request, cancellationToken);
        return Ok(ApiResponse<DanhGiaSanPhamResponse>.Ok(
            data,
            request.XacNhan ? "Đã xác nhận phiếu giảng viên." : "Đã bỏ xác nhận phiếu giảng viên.",
            TraceId));
    }

    /// <summary>Giáo vụ/Admin xoá mềm phiếu giảng viên (chưa xác nhận, điểm chưa khóa).</summary>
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
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá phiếu giảng viên chấm.", TraceId));
    }
}
