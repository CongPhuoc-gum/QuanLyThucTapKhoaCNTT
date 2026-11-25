using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Recruitment;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Hồ sơ cá nhân (CV) của sinh viên: mỗi SV tạo nhiều hồ sơ, chọn 1 hồ sơ khi ứng tuyển.
/// Giảng viên/giáo vụ xem được CV của sinh viên; doanh nghiệp chỉ xem CV đã nộp vào bài của mình.
/// </summary>
[ApiController]
[Route("api/v1/ho-so-ca-nhan")]
[Authorize]
public class HoSoCaNhanController : ControllerBase
{
    private readonly IHoSoCaNhanService _service;

    public HoSoCaNhanController(IHoSoCaNhanService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách hồ sơ (sinh viên: của mình; giảng viên/giáo vụ: ?maSinhVien=...).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<HoSoCaNhanResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DanhSach([FromQuery] HoSoCaNhanQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<List<HoSoCaNhanResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một hồ sơ (kèm kỹ năng, kinh nghiệm, chứng chỉ đã chọn).</summary>
    [HttpGet("{maHoSoCaNhan}")]
    [ProducesResponseType(typeof(ApiResponse<HoSoCaNhanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maHoSoCaNhan, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maHoSoCaNhan, cancellationToken);
        return Ok(ApiResponse<HoSoCaNhanResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên tạo hồ sơ mới.</summary>
    [HttpPost]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<HoSoCaNhanResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] LuuHoSoCaNhanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<HoSoCaNhanResponse>.Ok(data, "Đã tạo hồ sơ.", TraceId));
    }

    /// <summary>Sinh viên sửa hồ sơ của mình.</summary>
    [HttpPut("{maHoSoCaNhan}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<HoSoCaNhanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(string maHoSoCaNhan, [FromBody] LuuHoSoCaNhanRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maHoSoCaNhan, request, cancellationToken);
        return Ok(ApiResponse<HoSoCaNhanResponse>.Ok(data, "Đã cập nhật hồ sơ.", TraceId));
    }

    /// <summary>Sinh viên xóa hồ sơ chưa dùng để ứng tuyển.</summary>
    [HttpDelete("{maHoSoCaNhan}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Xoa(string maHoSoCaNhan, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maHoSoCaNhan, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xóa hồ sơ.", TraceId));
    }

    /// <summary>Sinh viên tải file CV PDF (tối đa 5 MB) cho hồ sơ của mình.</summary>
    [HttpPost("{maHoSoCaNhan}/file-cv")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<HoSoCaNhanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaiFileCv(
        string maHoSoCaNhan,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        if (file is not null)
            await file.CopyToAsync(stream, cancellationToken);

        var data = await _service.TaiFileCvAsync(
            maHoSoCaNhan,
            file?.FileName ?? string.Empty,
            file?.ContentType,
            stream.ToArray(),
            cancellationToken);

        return Ok(ApiResponse<HoSoCaNhanResponse>.Ok(data, "Đã tải file CV.", TraceId));
    }

    /// <summary>Tải nội dung file CV PDF (chủ hồ sơ, GV/GV, doanh nghiệp có quyền xem).</summary>
    [HttpGet("{maHoSoCaNhan}/file-cv")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TaiXuongFileCv(string maHoSoCaNhan, CancellationToken cancellationToken)
    {
        var file = await _service.LayFileCvAsync(maHoSoCaNhan, cancellationToken);
        return File(file.DuLieu, file.LoaiFile, file.TenFile);
    }

    /// <summary>Sinh viên xóa file CV PDF khỏi hồ sơ của mình.</summary>
    [HttpDelete("{maHoSoCaNhan}/file-cv")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> XoaFileCv(string maHoSoCaNhan, CancellationToken cancellationToken)
    {
        await _service.XoaFileCvAsync(maHoSoCaNhan, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xóa file CV.", TraceId));
    }

    /// <summary>Giảng viên/giáo vụ tìm sinh viên để thêm vào bài tuyển dụng.</summary>
    [HttpGet("sinh-vien")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<List<SinhVienChonResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> TimSinhVien([FromQuery] string? tuKhoa, CancellationToken cancellationToken)
    {
        var data = await _service.TimSinhVienAsync(tuKhoa, cancellationToken);
        return Ok(ApiResponse<List<SinhVienChonResponse>>.Ok(data, null, TraceId));
    }
}
