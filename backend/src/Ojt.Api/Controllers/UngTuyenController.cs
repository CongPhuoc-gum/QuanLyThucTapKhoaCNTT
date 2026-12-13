using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Hồ sơ ứng tuyển thực tập: SV nộp – DN phỏng vấn online – DN tiếp nhận/ từ chối (P2.4 – P2.6).
/// </summary>
[ApiController]
[Route("api/v1/ung-tuyen")]
[Authorize]
public class UngTuyenController : ControllerBase
{
    private readonly IUngTuyenService _service;

    public UngTuyenController(IUngTuyenService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách hồ sơ ứng tuyển (đã áp DataScope theo vai trò).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<HoSoUngTuyenResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> DanhSach([FromQuery] HoSoUngTuyenQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<HoSoUngTuyenResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết hồ sơ ứng tuyển (SV chỉ xem hồ sơ của mình, DN chỉ xem bài của mình).</summary>
    [HttpGet("{maHoSo}")]
    [ProducesResponseType(typeof(ApiResponse<HoSoUngTuyenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maHoSo, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maHoSo, cancellationToken);
        return Ok(ApiResponse<HoSoUngTuyenResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên nộp hồ sơ vào một bài tuyển dụng (mỗi bài 1 hồ sơ).</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<HoSoUngTuyenResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> NopHoSo([FromBody] NopHoSoRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.NopHoSoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<HoSoUngTuyenResponse>.Ok(data, "Nộp hồ sơ ứng tuyển thành công.", TraceId));
    }

    /// <summary>Giảng viên/giáo vụ/admin thêm hồ sơ sinh viên vào bài tuyển dụng còn thiếu.</summary>
    [HttpPost("them-sinh-vien")]
    [Authorize(Roles = VaiTro.GiangVien + "," + VaiTro.GiaoVu + "," + VaiTro.Admin)]
    [ProducesResponseType(typeof(ApiResponse<HoSoUngTuyenResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ThemSinhVien([FromBody] ThemSinhVienVaoBaiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ThemSinhVienAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<HoSoUngTuyenResponse>.Ok(data, "Đã thêm sinh viên vào bài tuyển dụng.", TraceId));
    }

    /// <summary>Sinh viên hủy hồ sơ chưa có kết quả (hồ sơ random chốt danh sách bị chặn 409).</summary>
    [HttpDelete("{maHoSo}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Huy(string maHoSo, CancellationToken cancellationToken)
    {
        await _service.HuyAsync(maHoSo, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã hủy hồ sơ ứng tuyển.", TraceId));
    }

    /// <summary>Doanh nghiệp mời sinh viên phỏng vấn online.</summary>
    [HttpPatch("{maHoSo}/moi-phong-van")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<HoSoUngTuyenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> MoiPhongVan(string maHoSo, [FromBody] MoiPhongVanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.MoiPhongVanAsync(maHoSo, request, cancellationToken);
        return Ok(ApiResponse<HoSoUngTuyenResponse>.Ok(data, "Đã gửi lời mời phỏng vấn.", TraceId));
    }

    /// <summary>Doanh nghiệp nhập kết quả phỏng vấn; tiếp nhận sẽ trừ slot trong transaction.</summary>
    [HttpPatch("{maHoSo}/ket-qua")]
    [Authorize(Roles = VaiTro.NhanVienDN)]
    [ProducesResponseType(typeof(ApiResponse<KetQuaTiepNhanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> KetQua(string maHoSo, [FromBody] KetQuaPhongVanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.KetQuaPhongVanAsync(maHoSo, request, cancellationToken);
        return Ok(ApiResponse<KetQuaTiepNhanResponse>.Ok(
            data,
            request.TiepNhan ? "Đã tiếp nhận sinh viên." : "Đã từ chối sinh viên.",
            TraceId));
    }

    /// <summary>HR gán mentor phụ trách cho hồ sơ đã lọc.</summary>
    [HttpPatch("{maHoSo}/gan-mentor")]
    [Authorize(Roles = $"{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<HoSoUngTuyenResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> GanMentor(string maHoSo, [FromBody] GanMentorRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.GanMentorAsync(maHoSo, request, cancellationToken);
        return Ok(ApiResponse<HoSoUngTuyenResponse>.Ok(data, "Đã gán mentor phụ trách.", TraceId));
    }

    /// <summary>Danh sách mentor của doanh nghiệp (dùng cho hộp chọn gán mentor).</summary>
    [HttpGet("mentor")]
    [Authorize(Roles = $"{VaiTro.NhanVienDN},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<NhanVienDnResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSachMentor([FromQuery] string? maDoanhNghiep, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachMentorAsync(maDoanhNghiep, cancellationToken);
        return Ok(ApiResponse<List<NhanVienDnResponse>>.Ok(data, null, TraceId));
    }
}
