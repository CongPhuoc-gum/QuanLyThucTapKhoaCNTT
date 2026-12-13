using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Đợt thực tập tốt nghiệp (P2.1).
/// Mọi vai trò đã đăng nhập đều xem được; chỉ Trưởng bộ môn / Admin được tạo, sửa, đổi trạng thái và xoá đợt.
/// Giáo vụ không còn tạo/sửa đợt (chỉ nạp sinh viên/import đăng ký môn như cũ).
/// </summary>
[ApiController]
[Route("api/v1/dot-ojt")]
[Authorize]
public class DotOjtController : ControllerBase
{
    private readonly IDotOjtService _service;

    public DotOjtController(IDotOjtService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách đợt thực tập có phân trang, lọc theo trạng thái / năm học / từ khóa.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DotOjtResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DotOjtQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DotOjtResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một đợt thực tập.</summary>
    [HttpGet("{maDot}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDot, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Tạo đợt thực tập mới (Trưởng bộ môn / Admin).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoDotOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<DotOjtResponse>.Ok(data, "Tạo đợt thực tập thành công.", TraceId));
    }

    /// <summary>Cập nhật đợt thực tập (Trưởng bộ môn / Admin).</summary>
    [HttpPut("{maDot}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Sua(string maDot, [FromBody] SuaDotOjtRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, "Cập nhật đợt thực tập thành công.", TraceId));
    }

    /// <summary>Đổi trạng thái đợt: ChuanBi → DangDienRa → DaKetThuc → DaKhoa (Trưởng bộ môn / Admin).</summary>
    [HttpPatch("{maDot}/trang-thai")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DotOjtResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DoiTrangThai(string maDot, [FromBody] DoiTrangThaiDotRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DoiTrangThaiAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<DotOjtResponse>.Ok(data, "Đã đổi trạng thái đợt thực tập.", TraceId));
    }

    /// <summary>Xoá mềm đợt thực tập (chỉ khi đang Chuẩn bị và chưa có bài tuyển dụng; Trưởng bộ môn / Admin).</summary>
    [HttpDelete("{maDot}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maDot, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maDot, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá đợt thực tập.", TraceId));
    }

    /// <summary>Danh sách thành phần điểm động của đợt (Đợt 2A: chỉ cấu hình, công thức điểm ở Đợt 3).</summary>
    [HttpGet("/api/v1/dot/{maDot}/thanh-phan-diem")]
    [ProducesResponseType(typeof(ApiResponse<List<ThanhPhanDiemResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSachThanhPhanDiem(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachThanhPhanDiemAsync(maDot, cancellationToken);
        return Ok(ApiResponse<List<ThanhPhanDiemResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>
    /// Thay toàn bộ cấu hình thành phần điểm (Trưởng bộ môn/Admin): tổng phải bằng 100,
    /// tên không trùng; khóa sửa (409) khi đợt đã có điểm đầu tiên.
    /// </summary>
    [HttpPut("/api/v1/dot/{maDot}/thanh-phan-diem")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<ThanhPhanDiemResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> LuuThanhPhanDiem(
        string maDot,
        [FromBody] LuuThanhPhanDiemRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.LuuThanhPhanDiemAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<List<ThanhPhanDiemResponse>>.Ok(data, "Đã lưu cấu hình thành phần điểm.", TraceId));
    }
}
