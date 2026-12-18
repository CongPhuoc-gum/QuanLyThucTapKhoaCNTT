using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Hội đồng chấm điểm (Đợt 3B): Trưởng bộ môn/Admin quản trị; giảng viên chỉ thấy hội đồng mình là thành viên.
/// </summary>
[ApiController]
[Route("api/v1/hoi-dong")]
[Authorize]
public class HoiDongController : ControllerBase
{
    private readonly IHoiDongService _service;

    public HoiDongController(IHoiDongService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách hội đồng của đợt (lọc theo maDot tùy chọn).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.TrungKhoa},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu},{VaiTro.GiangVien}")]
    [ProducesResponseType(typeof(ApiResponse<List<HoiDongResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSach([FromQuery] string? maDot, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(maDot, cancellationToken);
        return Ok(ApiResponse<List<HoiDongResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>
    /// Danh sách giảng viên đang hoạt động cho ô chọn thành viên (chỉ Trưởng bộ môn/Admin —
    /// endpoint riêng vì /nguoi-dung chỉ mở cho Admin/Giáo vụ).
    /// </summary>
    [HttpGet("giang-vien")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<GiangVienChonResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSachGiangVien(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachGiangVienChonAsync(cancellationToken);
        return Ok(ApiResponse<List<GiangVienChonResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Tạo hội đồng (Trưởng bộ môn/Admin tự chọn số thành viên).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<HoiDongResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoHoiDongRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<HoiDongResponse>.Ok(data, "Đã tạo hội đồng chấm điểm.", TraceId));
    }

    /// <summary>Tạo hàng loạt nhiều hội đồng kèm sinh viên trong 1 transaction (wizard Chia hội đồng).</summary>
    [HttpPost("them-hang-loat")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<HoiDongResponse>>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ThemHangLoat(
        [FromBody] TaoHangLoatHoiDongRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.ThemHangLoatAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<List<HoiDongResponse>>.Ok(data, "Đã tạo các hội đồng chấm điểm.", TraceId));
    }

    /// <summary>Cập nhật hội đồng + đồng bộ thành viên (gỡ GV đã nhập điểm → 409).</summary>
    [HttpPut("{maHoiDong}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<HoiDongResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(
        string maHoiDong,
        [FromBody] SuaHoiDongRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maHoiDong, request, cancellationToken);
        return Ok(ApiResponse<HoiDongResponse>.Ok(data, "Đã cập nhật hội đồng.", TraceId));
    }

    /// <summary>Xoá mềm hội đồng (đã có điểm hội đồng → 409).</summary>
    [HttpDelete("{maHoiDong}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maHoiDong, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maHoiDong, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá hội đồng.", TraceId));
    }

    /// <summary>Gán sinh viên (đã đăng ký đợt) vào hội đồng.</summary>
    [HttpPost("{maHoiDong}/sinh-vien")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<HoiDongResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GanSinhVien(
        string maHoiDong,
        [FromBody] GanSinhVienHoiDongRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.GanSinhVienAsync(maHoiDong, request, cancellationToken);
        return Ok(ApiResponse<HoiDongResponse>.Ok(data, "Đã gán sinh viên vào hội đồng.", TraceId));
    }

    /// <summary>Gỡ sinh viên khỏi hội đồng (đã có điểm hội đồng → 409).</summary>
    [HttpDelete("{maHoiDong}/sinh-vien/{maSinhVien}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GoSinhVien(
        string maHoiDong,
        string maSinhVien,
        CancellationToken cancellationToken)
    {
        await _service.GoSinhVienAsync(maHoiDong, maSinhVien, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã gỡ sinh viên khỏi hội đồng.", TraceId));
    }
}
