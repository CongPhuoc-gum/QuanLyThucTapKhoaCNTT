using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>Danh mục biểu mẫu (link ngoài): đọc mọi vai trò đăng nhập, GiáoVu/Admin quản lý (Đợt 2A).</summary>
[ApiController]
[Route("api/v1/bieu-mau")]
[Authorize]
public class BieuMauController : ControllerBase
{
    private readonly IBieuMauService _service;

    public BieuMauController(IBieuMauService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Danh sách biểu mẫu; truyền maDot để gồm mẫu chuẩn + biểu mẫu riêng của đợt.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<BieuMauResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] string? maDot, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(maDot, cancellationToken);
        return Ok(ApiResponse<List<BieuMauResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Tải lên/thay file thật cho biểu mẫu (multipart, GiáoVu/Admin).</summary>
    [HttpPost("{maBieuMau}/file")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<BieuMauResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadFile(string maBieuMau, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("Chưa chọn file tải lên.", null, TraceId));

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var data = await _service.UploadFileAsync(maBieuMau, file.FileName, file.ContentType, ms.ToArray(), cancellationToken);
        return Ok(ApiResponse<BieuMauResponse>.Ok(data, "Đã tải lên file biểu mẫu.", TraceId));
    }

    /// <summary>Tải xuống file biểu mẫu đã tải lên (mọi vai trò đăng nhập).</summary>
    [HttpGet("{maBieuMau}/file")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TaiFile(string maBieuMau, CancellationToken cancellationToken)
    {
        var file = await _service.LayFileAsync(maBieuMau, cancellationToken);
        return File(file.DuLieu, file.ContentType, file.TenFile);
    }

    /// <summary>Nhân bản bộ biểu mẫu chuẩn còn thiếu cho đợt (GiáoVu/Trưởng bộ môn/Admin).</summary>
    [HttpPost("dot/{maDot}/clone-chuan")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<CloneBieuMauChuanResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CloneChuan(string maDot, CancellationToken cancellationToken)
    {
        var data = await _service.NhanBanChuanChoDotAsync(maDot, null, cancellationToken);
        return Ok(ApiResponse<CloneBieuMauChuanResponse>.Ok(data, "Đã nhân bản bộ biểu mẫu chuẩn cho đợt.", TraceId));
    }

    /// <summary>Danh sách mục biểu mẫu (HKDN/TTTN/TTCM…).</summary>
    [HttpGet("muc")]
    [ProducesResponseType(typeof(ApiResponse<List<MucBieuMauResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSachMuc(CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachMucAsync(cancellationToken);
        return Ok(ApiResponse<List<MucBieuMauResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Tạo mục biểu mẫu mới (GiáoVu/Admin).</summary>
    [HttpPost("muc")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<MucBieuMauResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaoMuc([FromBody] MucBieuMauRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoMucAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<MucBieuMauResponse>.Ok(data, "Đã thêm mục biểu mẫu.", TraceId));
    }

    /// <summary>Cập nhật mục biểu mẫu (GiáoVu/Admin).</summary>
    [HttpPut("muc/{maMuc}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<MucBieuMauResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaMuc(string maMuc, [FromBody] MucBieuMauRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaMucAsync(maMuc, request, cancellationToken);
        return Ok(ApiResponse<MucBieuMauResponse>.Ok(data, "Đã cập nhật mục biểu mẫu.", TraceId));
    }

    /// <summary>Xoá mềm mục biểu mẫu (chặn khi mục đang có biểu mẫu).</summary>
    [HttpDelete("muc/{maMuc}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> XoaMuc(string maMuc, CancellationToken cancellationToken)
    {
        await _service.XoaMucAsync(maMuc, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá mục biểu mẫu.", TraceId));
    }

    /// <summary>Thêm biểu mẫu (GiáoVu/Admin).</summary>
    [HttpPost]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BieuMauResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Tao([FromBody] TaoBieuMauRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<BieuMauResponse>.Ok(data, "Đã thêm biểu mẫu.", TraceId));
    }

    /// <summary>Cập nhật biểu mẫu (GiáoVu/Admin).</summary>
    [HttpPut("{maBieuMau}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<BieuMauResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Sua(
        string maBieuMau,
        [FromBody] SuaBieuMauRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.SuaAsync(maBieuMau, request, cancellationToken);
        return Ok(ApiResponse<BieuMauResponse>.Ok(data, "Đã cập nhật biểu mẫu.", TraceId));
    }

    /// <summary>Xoá mềm biểu mẫu (GiáoVu/Admin).</summary>
    [HttpDelete("{maBieuMau}")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Xoa(string maBieuMau, CancellationToken cancellationToken)
    {
        await _service.XoaAsync(maBieuMau, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá biểu mẫu.", TraceId));
    }
}
