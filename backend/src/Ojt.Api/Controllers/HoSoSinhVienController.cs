using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Internship;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Hồ sơ sinh viên: chứng chỉ ngoại ngữ (giáo vụ xác minh), kỹ năng theo danh mục và
/// kinh nghiệm làm việc. Sinh viên chỉ ghi dữ liệu của mình (P3.7).
/// </summary>
[ApiController]
[Route("api/v1/ho-so-sinh-vien")]
[Authorize]
public class HoSoSinhVienController : ControllerBase
{
    private readonly IHoSoSinhVienService _service;

    public HoSoSinhVienController(IHoSoSinhVienService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    // ===================================================================
    // Thông tin cơ bản (MSSV/lớp/ngành)
    // ===================================================================

    /// <summary>Thông tin cơ bản của sinh viên đang đăng nhập (gồm ngành đào tạo).</summary>
    [HttpGet("thong-tin")]
    [ProducesResponseType(typeof(ApiResponse<ThongTinSinhVienResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ThongTinSinhVien(CancellationToken cancellationToken)
    {
        var data = await _service.ThongTinSinhVienAsync(cancellationToken);
        return Ok(ApiResponse<ThongTinSinhVienResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên chọn/cập nhật ngành đào tạo của mình từ danh mục nganh.</summary>
    [HttpPut("thong-tin/nganh")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<ThongTinSinhVienResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CapNhatNganh([FromBody] CapNhatNganhRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.CapNhatNganhAsync(request, cancellationToken);
        return Ok(ApiResponse<ThongTinSinhVienResponse>.Ok(data, "Đã cập nhật ngành đào tạo.", TraceId));
    }

    // ===================================================================
    // Chứng chỉ ngoại ngữ
    // ===================================================================

    /// <summary>Danh sách chứng chỉ ngoại ngữ (SV: của mình; quản lý: lọc theo maSinhVien).</summary>
    [HttpGet("chung-chi")]
    [ProducesResponseType(typeof(ApiResponse<List<ChungChiResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSachChungChi([FromQuery] ChungChiQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachChungChiAsync(query, cancellationToken);
        return Ok(ApiResponse<List<ChungChiResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên thêm chứng chỉ ngoại ngữ (trạng thái chờ xác minh).</summary>
    [HttpPost("chung-chi")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<ChungChiResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaoChungChi([FromBody] TaoChungChiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoChungChiAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<ChungChiResponse>.Ok(data, "Đã thêm chứng chỉ ngoại ngữ.", TraceId));
    }

    /// <summary>Sinh viên sửa chứng chỉ chưa được xác minh (sửa xong quay về chờ xác minh).</summary>
    [HttpPut("chung-chi/{maChungChi}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<ChungChiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaChungChi(string maChungChi, [FromBody] SuaChungChiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaChungChiAsync(maChungChi, request, cancellationToken);
        return Ok(ApiResponse<ChungChiResponse>.Ok(data, "Đã cập nhật chứng chỉ ngoại ngữ.", TraceId));
    }

    /// <summary>Trưởng bộ môn/Admin xác minh hoặc từ chối chứng chỉ ngoại ngữ.</summary>
    [HttpPatch("chung-chi/{maChungChi}/xac-minh")]
    [Authorize(Roles = $"{VaiTro.TrungBoMon},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<ChungChiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> XacMinhChungChi(string maChungChi, [FromBody] XacMinhChungChiRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.XacMinhChungChiAsync(maChungChi, request, cancellationToken);
        return Ok(ApiResponse<ChungChiResponse>.Ok(
            data,
            request.Duyet ? "Đã xác minh chứng chỉ." : "Đã từ chối chứng chỉ.",
            TraceId));
    }

    /// <summary>Sinh viên tải lên file scan chứng chỉ (ảnh/PDF tối đa 4MB, multipart).</summary>
    [HttpPost("chung-chi/{maChungChi}/file")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<ChungChiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UploadFileChungChi(string maChungChi, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(ApiResponse<object>.Fail("Chưa chọn file tải lên.", null, TraceId));

        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, cancellationToken);
        var data = await _service.UploadFileChungChiAsync(maChungChi, file.FileName, file.ContentType, ms.ToArray(), cancellationToken);
        return Ok(ApiResponse<ChungChiResponse>.Ok(data, "Đã tải lên file scan chứng chỉ.", TraceId));
    }

    /// <summary>Xem/tải file scan chứng chỉ (SV chủ chứng chỉ, GVHD, Trưởng bộ môn/Lãnh đạo/Admin, Giáo vụ).</summary>
    [HttpGet("chung-chi/{maChungChi}/file")]
    [Authorize(Roles = $"{VaiTro.SinhVien},{VaiTro.GiangVien},{VaiTro.GiaoVu},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.TrungKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TaiFileChungChi(string maChungChi, CancellationToken cancellationToken)
    {
        var file = await _service.LayFileChungChiAsync(maChungChi, cancellationToken);
        return File(file.DuLieu, file.ContentType, file.TenFile);
    }

    /// <summary>Sinh viên xoá chứng chỉ chưa được xác minh.</summary>
    [HttpDelete("chung-chi/{maChungChi}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> XoaChungChi(string maChungChi, CancellationToken cancellationToken)
    {
        await _service.XoaChungChiAsync(maChungChi, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá chứng chỉ ngoại ngữ.", TraceId));
    }

    // ===================================================================
    // Kỹ năng
    // ===================================================================

    /// <summary>Danh sách kỹ năng của sinh viên kèm tên danh mục.</summary>
    [HttpGet("ky-nang")]
    [ProducesResponseType(typeof(ApiResponse<List<KyNangResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSachKyNang([FromQuery] KyNangQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachKyNangAsync(query, cancellationToken);
        return Ok(ApiResponse<List<KyNangResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên khai kỹ năng theo danh mục (khôi phục nếu bản ghi cũ đã xoá mềm).</summary>
    [HttpPost("ky-nang")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<KyNangResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaoKyNang([FromBody] TaoKyNangRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoKyNangAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<KyNangResponse>.Ok(data, "Đã thêm kỹ năng.", TraceId));
    }

    /// <summary>Sinh viên sửa mức độ / số năm kinh nghiệm / mô tả kỹ năng.</summary>
    [HttpPut("ky-nang/{maKyNang}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<KyNangResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaKyNang(string maKyNang, [FromBody] SuaKyNangRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaKyNangAsync(maKyNang, request, cancellationToken);
        return Ok(ApiResponse<KyNangResponse>.Ok(data, "Đã cập nhật kỹ năng.", TraceId));
    }

    /// <summary>Sinh viên xoá mềm kỹ năng.</summary>
    [HttpDelete("ky-nang/{maKyNang}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> XoaKyNang(string maKyNang, CancellationToken cancellationToken)
    {
        await _service.XoaKyNangAsync(maKyNang, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá kỹ năng.", TraceId));
    }

    // ===================================================================
    // Kinh nghiệm
    // ===================================================================

    /// <summary>Danh sách kinh nghiệm làm việc của sinh viên.</summary>
    [HttpGet("kinh-nghiem")]
    [ProducesResponseType(typeof(ApiResponse<List<KinhNghiemResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DanhSachKinhNghiem([FromQuery] KinhNghiemQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachKinhNghiemAsync(query, cancellationToken);
        return Ok(ApiResponse<List<KinhNghiemResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên thêm kinh nghiệm làm việc.</summary>
    [HttpPost("kinh-nghiem")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<KinhNghiemResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> TaoKinhNghiem([FromBody] TaoKinhNghiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.TaoKinhNghiemAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<KinhNghiemResponse>.Ok(data, "Đã thêm kinh nghiệm làm việc.", TraceId));
    }

    /// <summary>Sinh viên sửa kinh nghiệm làm việc.</summary>
    [HttpPut("kinh-nghiem/{maKinhNghiem}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<KinhNghiemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SuaKinhNghiem(string maKinhNghiem, [FromBody] SuaKinhNghiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.SuaKinhNghiemAsync(maKinhNghiem, request, cancellationToken);
        return Ok(ApiResponse<KinhNghiemResponse>.Ok(data, "Đã cập nhật kinh nghiệm làm việc.", TraceId));
    }

    /// <summary>Sinh viên xoá mềm kinh nghiệm làm việc.</summary>
    [HttpDelete("kinh-nghiem/{maKinhNghiem}")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> XoaKinhNghiem(string maKinhNghiem, CancellationToken cancellationToken)
    {
        await _service.XoaKinhNghiemAsync(maKinhNghiem, cancellationToken);
        return Ok(ApiResponse<object>.Ok(null!, "Đã xoá kinh nghiệm làm việc.", TraceId));
    }
}
