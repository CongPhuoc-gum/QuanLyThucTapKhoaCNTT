using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Bài tuyển dụng thực tập (P2.2) và duyệt bài (P2.3).
/// </summary>
[ApiController]
[Route("api/v1/bai-tuyen-dung")]
[Authorize]
public class BaiTuyenDungController : ControllerBase
{
    private readonly IBaiTuyenDungService _service;

    public BaiTuyenDungController(IBaiTuyenDungService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>
    /// Danh sách bài tuyển dụng — đã áp DataScope:
    /// SV chỉ thấy bài đã duyệt và còn tuyển, DN chỉ thấy bài của mình.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BaiTuyenDungResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DanhSach([FromQuery] BaiTuyenDungQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<BaiTuyenDungResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Danh mục kỹ năng để doanh nghiệp chọn khi đăng bài.</summary>
    [HttpGet("ky-nang")]
    [ProducesResponseType(typeof(ApiResponse<List<DanhMucKyNangResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DanhSachKyNang(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachKyNangAsync(cancellationToken);
        return Ok(ApiResponse<List<DanhMucKyNangResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết bài tuyển dụng (áp DataScope — truy cập chéo trả 404).</summary>
    [HttpGet("{maBai}")]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maBai, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maBai, cancellationToken);
        return Ok(ApiResponse<BaiTuyenDungResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Doanh nghiệp đăng bài tuyển dụng mới (chờ giáo vụ duyệt).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoBaiTuyenDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<BaiTuyenDungResponse>.Ok(data, "Đăng bài tuyển dụng thành công, chờ duyệt.", TraceId));
    }

    /// <summary>Doanh nghiệp sửa bài tuyển dụng (chỉ bài chờ duyệt hoặc bị trả về).</summary>
    [HttpPut("{maBai}")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sua(string maBai, [FromBody] SuaBaiTuyenDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maBai, request, cancellationToken);
        return Ok(ApiResponse<BaiTuyenDungResponse>.Ok(data, "Cập nhật bài tuyển dụng thành công.", TraceId));
    }

    /// <summary>Trưởng bộ môn / Admin duyệt bài — sau khi duyệt sinh viên mới thấy. Giáo vụ chỉ xem.</summary>
    [HttpPatch("{maBai}/duyet")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Duyet(string maBai, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetAsync(maBai, cancellationToken);
        return Ok(ApiResponse<BaiTuyenDungResponse>.Ok(data, "Đã duyệt bài tuyển dụng.", TraceId));
    }

    /// <summary>Trưởng bộ môn / Admin trả bài về doanh nghiệp kèm lý do. Giáo vụ chỉ xem.</summary>
    [HttpPatch("{maBai}/tra-ve")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TraVe(string maBai, [FromBody] TraVeBaiTuyenDungRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TraVeAsync(maBai, request, cancellationToken);
        return Ok(ApiResponse<BaiTuyenDungResponse>.Ok(data, "Đã trả bài tuyển dụng về doanh nghiệp.", TraceId));
    }

    /// <summary>Giáo vụ / Admin đóng bài (bài spam, sai nội dung); doanh nghiệp chỉ đóng khi đã tuyển đủ chỉ tiêu.</summary>
    [HttpPatch("{maBai}/dong")]
    [Authorize(Roles = $"{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BaiTuyenDungResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Dong(string maBai, CancellationToken cancellationToken)
    {
        var data = await _service.DongAsync(maBai, cancellationToken);
        return Ok(ApiResponse<BaiTuyenDungResponse>.Ok(data, "Đã đóng bài tuyển dụng.", TraceId));
    }

    /// <summary>Xoá mềm bài tuyển dụng (chưa duyệt, chưa có hồ sơ ứng tuyển).</summary>
    [HttpDelete("{maBai}")]
    [Authorize(Roles = $"{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maBai, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maBai, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá bài tuyển dụng.", TraceId));
    }
}
