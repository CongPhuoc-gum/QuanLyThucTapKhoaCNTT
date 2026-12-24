using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Phiên thực tập: giáo vụ tạo sau khi sinh viên được doanh nghiệp tiếp nhận, gán giảng viên
/// hướng dẫn và quản lý trạng thái thực tập (P3.1).
/// </summary>
[ApiController]
[Route("api/v1/phien-ojt")]
[Authorize]
public class PhienOjtController : ControllerBase
{
    private readonly IPhienOjtService _service;

    public PhienOjtController(IPhienOjtService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách phiên thực tập (đã áp DataScope theo vai trò đăng nhập).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PhienOjtResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] PhienOjtQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<PhienOjtResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết phiên thực tập (SV/GV/DN chỉ xem phiên liên quan tới mình).</summary>
    [HttpGet("{maPhien}")]
    [ProducesResponseType(typeof(ApiResponse<PhienOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maPhien, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maPhien, cancellationToken);
        return Ok(ApiResponse<PhienOjtResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Giáo vụ tạo phiên thực tập cho sinh viên.</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PhienOjtResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoPhienOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<PhienOjtResponse>.Ok(data, "Tạo phiên thực tập thành công.", TraceId));
    }

    /// <summary>
    /// Import danh sách phân công thực tập từ Excel (mẫu QĐ HKDN). Tự tạo tài khoản
    /// sinh viên và doanh nghiệp còn thiếu theo tùy chọn; dòng lỗi được báo lại riêng.
    /// </summary>
    [HttpPost("import")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<ImportPhienOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Import([FromBody] ImportPhienOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ImportAsync(request, cancellationToken);
        return Ok(ApiResponse<ImportPhienOjtResponse>.Ok(
            data,
            $"Import xong: {data.ThanhCong} thành công, {data.BoQua} bỏ qua, {data.ThatBai} lỗi.",
            TraceId));
    }

    /// <summary>Cập nhật doanh nghiệp, mentor, giảng viên hướng dẫn của phiên.</summary>
    [HttpPut("{maPhien}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PhienOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maPhien, [FromBody] SuaPhienOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maPhien, request, cancellationToken);
        return Ok(ApiResponse<PhienOjtResponse>.Ok(data, "Cập nhật phiên thực tập thành công.", TraceId));
    }

    /// <summary>Đổi trạng thái phiên: hoàn thành / rút / bảo lưu / ngừng.</summary>
    [HttpPatch("{maPhien}/trang-thai")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PhienOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DoiTrangThai(string maPhien, [FromBody] DoiTrangThaiPhienRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DoiTrangThaiAsync(maPhien, request, cancellationToken);
        return Ok(ApiResponse<PhienOjtResponse>.Ok(data, "Đã cập nhật trạng thái phiên thực tập.", TraceId));
    }

    /// <summary>Xoá mềm phiên thực tập (chỉ khi chưa có nhật ký / bài nộp).</summary>
    [HttpDelete("{maPhien}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maPhien, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maPhien, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá phiên thực tập.", TraceId));
    }

    /// <summary>
    /// Đặt phiên phụ làm phiên chính (Trưởng bộ môn/Admin): chỉ khi phiên chính hiện tại của SV đã rút/ngừng
    /// hoặc không còn; phiên chính cũ nếu còn sẽ bị hạ xuống phụ cùng lúc.
    /// </summary>
    [HttpPost("{maPhien}/dat-phien-chinh")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<PhienOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DatPhienChinh(string maPhien, CancellationToken cancellationToken)
    {
        var data = await _service.DatPhienChinhAsync(maPhien, cancellationToken);
        return Ok(ApiResponse<PhienOjtResponse>.Ok(data, "Đã đặt phiên này làm phiên chính.", TraceId));
    }
}
