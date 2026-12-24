using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Bộ rubric chấm điểm theo đợt (P4.1): Admin/Giáo vụ/Trưởng bộ môn cấu hình bộ tiêu chí cho doanh nghiệp (DN)
/// và giảng viên (GV); bộ đã dùng để chấm thì không sửa/xoá cấu trúc được nữa.
/// </summary>
[ApiController]
[Route("api/v1/rubrics")]
[Authorize]
public class RubricController : ControllerBase
{
    private readonly IRubricService _service;

    public RubricController(IRubricService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách bộ rubric (lọc theo đợt, loại DN/GV, trạng thái).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<BoRubricResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] RubricQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<BoRubricResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết bộ rubric kèm toàn bộ tiêu chí.</summary>
    [HttpGet("{maBoRubric}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maBoRubric, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maBoRubric, cancellationToken);
        return Ok(ApiResponse<BoRubricResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Admin/Giáo vụ/Trưởng bộ môn tạo bộ rubric kèm tiêu chí (tổng trọng số = 100).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoBoRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BoRubricResponse>.Ok(data, "Tạo bộ rubric thành công.", TraceId));
    }

    /// <summary>Nhân bản bộ rubric sang đợt đích ở trạng thái nháp (tạm ngưng) để sửa trọng số.</summary>
    [HttpPost("nhan-ban")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> NhanBan([FromBody] NhanBanBoRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.NhanBanAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BoRubricResponse>.Ok(data, "Đã nhân bản bộ rubric (bản nháp).", TraceId));
    }

    /// <summary>Sửa tên/mô tả; nếu gửi danh sách tiêu chí thì thay toàn bộ (chỉ khi chưa dùng để chấm).</summary>
    [HttpPut("{maBoRubric}")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maBoRubric, [FromBody] SuaBoRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maBoRubric, request, cancellationToken);
        return Ok(ApiResponse<BoRubricResponse>.Ok(data, "Cập nhật bộ rubric thành công.", TraceId));
    }

    /// <summary>Bật/tạm ngưng bộ rubric (bộ ngưng hoạt động không dùng để chấm được).</summary>
    [HttpPatch("{maBoRubric}/trang-thai")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DoiTrangThai(string maBoRubric, [FromBody] DoiTrangThaiBoRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DoiTrangThaiAsync(maBoRubric, request, cancellationToken);
        return Ok(ApiResponse<BoRubricResponse>.Ok(data, "Đã đổi trạng thái bộ rubric.", TraceId));
    }

    /// <summary>Xoá mềm bộ rubric (chỉ khi chưa có phiếu chấm nào dùng bộ này).</summary>
    [HttpDelete("{maBoRubric}")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maBoRubric, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maBoRubric, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá bộ rubric.", TraceId));
    }

    /// <summary>Thêm một tiêu chí vào bộ rubric (tổng trọng số không được vượt 100).</summary>
    [HttpPost("{maBoRubric}/tieu-chi")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ThemTieuChi(string maBoRubric, [FromBody] TieuChiRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ThemTieuChiAsync(maBoRubric, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BoRubricResponse>.Ok(data, "Đã thêm tiêu chí.", TraceId));
    }

    /// <summary>Sửa một tiêu chí trong bộ rubric.</summary>
    [HttpPut("{maBoRubric}/tieu-chi/{maTieuChi}")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaTieuChi(string maBoRubric, string maTieuChi, [FromBody] TieuChiRubricRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaTieuChiAsync(maBoRubric, maTieuChi, request, cancellationToken);
        return Ok(ApiResponse<BoRubricResponse>.Ok(data, "Đã cập nhật tiêu chí.", TraceId));
    }

    /// <summary>Xoá mềm một tiêu chí trong bộ rubric (chỉ khi bộ chưa dùng).</summary>
    [HttpDelete("{maBoRubric}/tieu-chi/{maTieuChi}")]
    [Authorize(Roles = $"{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.TrungBoMon}")]
    [ProducesResponseType(typeof(ApiResponse<BoRubricResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> XoaTieuChi(string maBoRubric, string maTieuChi, CancellationToken cancellationToken)
    {
        var data = await _service.XoaTieuChiAsync(maBoRubric, maTieuChi, cancellationToken);
        return Ok(ApiResponse<BoRubricResponse>.Ok(data, "Đã xoá tiêu chí.", TraceId));
    }
}
