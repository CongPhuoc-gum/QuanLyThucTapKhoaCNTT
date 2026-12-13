using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Phân công đợt (Đợt 2B): nhóm SV có việc, random chốt danh sách, xin DN mở thêm slot, random GVHD.
/// </summary>
[ApiController]
[Route("api/v1/dot/{maDot}/phan-cong")]
[Authorize]
public class PhanCongController : ControllerBase
{
    private readonly IPhanCongService _service;

    public PhanCongController(IPhanCongService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách SV của đợt chia 3 nhóm đã có việc / đang xử lý / chưa có việc.</summary>
    [HttpGet("sinh-vien")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<PhanCongSinhVienResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SinhVien(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.SinhVienCuaDotAsync(maDot, cancellationToken);
        return Ok(ApiResponse<PhanCongSinhVienResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Tin đủ điều kiện random + tin không PV đã hết slot (để xin thêm chỉ tiêu).</summary>
    [HttpGet("tin-random")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<TinRandomResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TinRandom(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.TinRandomAsync(maDot, cancellationToken);
        return Ok(ApiResponse<TinRandomResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xem trước random chốt danh sách (không ghi DB).</summary>
    [HttpPost("random/preview")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<RandomPreviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RandomPreview(
        string maDot,
        [FromBody] RandomPreviewRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.RandomPreviewAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<RandomPreviewResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xác nhận random chốt danh sách: tạo hồ sơ tiếp nhận bắt buộc trong 1 transaction.</summary>
    [HttpPost("random/confirm")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<RandomConfirmResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RandomConfirm(
        string maDot,
        [FromBody] RandomConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.RandomConfirmAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<RandomConfirmResponse>.Ok(
            data, $"Đã phân công bắt buộc {data.DaTao} sinh viên theo chốt danh sách.", TraceId));
    }

    /// <summary>Xem trước random GVHD cân bằng tải (không ghi DB).</summary>
    [HttpPost("random-gvhd/preview")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<GvhdPreviewResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RandomGvhdPreview(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.RandomGvhdPreviewAsync(maDot, cancellationToken);
        return Ok(ApiResponse<GvhdPreviewResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xác nhận random GVHD: gán GVHD cho các phiên trong 1 transaction.</summary>
    [HttpPost("random-gvhd/confirm")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<GvhdConfirmResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RandomGvhdConfirm(
        string maDot,
        [FromBody] GvhdConfirmRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.RandomGvhdConfirmAsync(maDot, request, cancellationToken);
        return Ok(ApiResponse<GvhdConfirmResponse>.Ok(data, $"Đã gán GVHD cho {data.DaGan} phiên.", TraceId));
    }

    /// <summary>Danh sách yêu cầu mở thêm chỉ tiêu của đợt (TBM/Lãnh đạo/Admin/Giáo vụ xem tiến độ).</summary>
    [HttpGet("/api/v1/dot/{maDot}/yeu-cau-them-slot")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin},{VaiTro.GiaoVu}")]
    [ProducesResponseType(typeof(ApiResponse<List<YeuCauThemSlotResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSachYeuCau(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachYeuCauAsync(maDot, cancellationToken);
        return Ok(ApiResponse<List<YeuCauThemSlotResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin gửi yêu cầu mở thêm chỉ tiêu cho một tin (kể cả tin đã hết slot/đã đóng).</summary>
    [HttpPost("/api/v1/bai-tuyen-dung/{maBai}/yeu-cau-them-slot")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<YeuCauThemSlotResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GuiYeuCauThemSlot(
        string maBai,
        [FromBody] TaoYeuCauThemSlotRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.GuiYeuCauThemSlotAsync(maBai, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<YeuCauThemSlotResponse>.Ok(data, "Đã gửi yêu cầu mở thêm chỉ tiêu tới doanh nghiệp.", TraceId));
    }

    /// <summary>HR/CaHai của DN phản hồi yêu cầu mở thêm chỉ tiêu (chấp nhận → cộng slot, mở lại tin đã đóng).</summary>
    [HttpPost("/api/v1/bai-tuyen-dung/{maBai}/yeu-cau-them-slot/{maYeuCau}/phan-hoi")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<YeuCauThemSlotResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PhanHoiYeuCau(
        string maBai,
        string maYeuCau,
        [FromBody] PhanHoiYeuCauRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.PhanHoiYeuCauAsync(maBai, maYeuCau, request, cancellationToken);
        return Ok(ApiResponse<YeuCauThemSlotResponse>.Ok(
            data,
            request.ChapNhan ? "Đã mở thêm chỉ tiêu theo yêu cầu." : "Đã từ chối yêu cầu mở thêm chỉ tiêu.",
            TraceId));
    }
}
