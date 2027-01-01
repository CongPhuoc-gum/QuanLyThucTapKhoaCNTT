using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.DeXuatDoanhNghiep;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Đề xuất doanh nghiệp (Đợt 1): GV/giáo vụ/Admin đề xuất, Trưởng bộ môn/Trưởng khoa/Admin duyệt,
/// Giáo vụ/Admin tạo doanh nghiệp và cấp tài khoản HR/Mentor.
/// </summary>
[ApiController]
[Route("api/v1/de-xuat-doanh-nghiep")]
[Authorize]
public class DeXuatDoanhNghiepController : ControllerBase
{
    private readonly IDeXuatDoanhNghiepService _service;

    public DeXuatDoanhNghiepController(IDeXuatDoanhNghiepService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Tạo đề xuất doanh nghiệp mới (giảng viên/Admin/lãnh đạo khoa).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin},{VaiTro.LanhDaoKhoa}")]
    [ProducesResponseType(typeof(ApiResponse<DeXuatDoanhNghiepResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoDeXuatDoanhNghiepRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DeXuatDoanhNghiepResponse>.Ok(data, "Đã gửi đề xuất doanh nghiệp, chờ Trưởng bộ môn/Trưởng khoa duyệt.", TraceId));
    }

    /// <summary>Danh sách đề xuất (người đề xuất chỉ thấy của mình; sinh viên/DN bị chặn 403).</summary>
    [HttpGet]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa}")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DeXuatDoanhNghiepResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSach([FromQuery] DeXuatDoanhNghiepQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DeXuatDoanhNghiepResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một đề xuất (truy cập chéo của người đề xuất khác → 404).</summary>
    [HttpGet("{maDeXuat}")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa}")]
    [ProducesResponseType(typeof(ApiResponse<DeXuatDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDeXuat, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDeXuat, cancellationToken);
        return Ok(ApiResponse<DeXuatDoanhNghiepResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Trưởng bộ môn/Trưởng khoa/Admin duyệt đề xuất (gửi mail cảm ơn tới DN).</summary>
    [HttpPost("{maDeXuat}/duyet")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DeXuatDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Duyet(string maDeXuat, CancellationToken cancellationToken)
    {
        var data = await _service.DuyetAsync(maDeXuat, cancellationToken);
        return Ok(ApiResponse<DeXuatDoanhNghiepResponse>.Ok(data, "Đã duyệt đề xuất doanh nghiệp.", TraceId));
    }

    /// <summary>Trưởng bộ môn/Trưởng khoa/Admin từ chối đề xuất kèm lý do.</summary>
    [HttpPost("{maDeXuat}/tu-choi")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DeXuatDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TuChoi(
        string maDeXuat,
        [FromBody] TuChoiDeXuatDoanhNghiepRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.TuChoiAsync(maDeXuat, request, cancellationToken);
        return Ok(ApiResponse<DeXuatDoanhNghiepResponse>.Ok(data, "Đã từ chối đề xuất doanh nghiệp.", TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin tạo doanh nghiệp từ đề xuất đã duyệt (trùng MST → dùng lại bản ghi cũ, reused=true).</summary>
    [HttpPost("{maDeXuat}/tao-doanh-nghiep")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<TaoDoanhNghiepTuDeXuatResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> TaoDoanhNghiep(string maDeXuat, CancellationToken cancellationToken)
    {
        var data = await _service.TaoDoanhNghiepAsync(maDeXuat, cancellationToken);
        var message = data.Reused
            ? "Đã có doanh nghiệp cùng mã số thuế trong hệ thống — đã gắn đề xuất với doanh nghiệp sẵn có."
            : "Đã tạo doanh nghiệp mới ở trạng thái đang hợp tác.";
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<TaoDoanhNghiepTuDeXuatResponse>.Ok(data, message, TraceId));
    }

    /// <summary>
    /// Trưởng bộ môn/Admin nhập/cập nhật thông tin HR/Mentor của đề xuất — dùng khi lúc gửi
    /// đề xuất chưa có thông tin liên hệ: bổ sung sau khi đã duyệt/tạo DN, trước khi cấp tài khoản.
    /// </summary>
    [HttpPatch("{maDeXuat}/thong-tin-hr-mentor")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DeXuatDoanhNghiepResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CapNhatThongTinHrMentor(
        string maDeXuat, [FromBody] CapNhatThongTinHrMentorRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.CapNhatThongTinHrMentorAsync(maDeXuat, request, cancellationToken);
        return Ok(ApiResponse<DeXuatDoanhNghiepResponse>.Ok(data, "Đã cập nhật thông tin HR/Mentor.", TraceId));
    }

    /// <summary>
    /// Trưởng bộ môn/Admin cấp tài khoản HR/Mentor từ đề xuất (mỗi người 1 mail riêng;
    /// response trả mật khẩu mặc định 1 lần để gửi lại bằng tay khi mail lỗi).
    /// </summary>
    [HttpPost("{maDeXuat}/cap-tai-khoan")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<CapTaiKhoanDeXuatResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CapTaiKhoan(string maDeXuat, CancellationToken cancellationToken)
    {
        var data = await _service.CapTaiKhoanAsync(maDeXuat, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<CapTaiKhoanDeXuatResponse>.Ok(data, "Đã cấp tài khoản nhân viên doanh nghiệp.", TraceId));
    }

    /// <summary>
    /// Cấp tài khoản HR/Mentor hàng loạt cho các DN đã tick chọn (từ đề xuất đã tạo DN).
    /// DN đã có tài khoản (409) được đánh dấu «đã cấp», không làm hỏng các DN còn lại.
    /// </summary>
    [HttpPost("cap-tai-khoan-hang-loat")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<CapTaiKhoanHangLoatResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CapTaiKhoanHangLoat([FromBody] CapTaiKhoanHangLoatRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.CapTaiKhoanHangLoatAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<CapTaiKhoanHangLoatResponse>.Ok(
                data, $"Đã xử lý {data.TongSo} doanh nghiệp: {data.SoDaCap} cấp mới, {data.SoBoQua} bỏ qua, {data.SoLoi} lỗi.", TraceId));
    }
}
