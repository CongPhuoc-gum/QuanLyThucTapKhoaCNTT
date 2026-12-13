using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Ojt.Application.Common;
using Ojt.Application.Scoring;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Api.Controllers;

/// <summary>
/// Điểm tổng kết P4.4–P4.6: giảng viên phụ trách chốt/ghi đè điểm (bắt buộc lý do),
/// giáo vụ/Admin khóa – công bố, sinh viên xem điểm sau khi khóa, dashboard và xuất CSV.
/// </summary>
[ApiController]
[Route("api/v1/diem-tong-ket")]
[Authorize]
public class DiemTongKetController : ControllerBase
{
    private readonly IDiemTongKetService _service;

    public DiemTongKetController(IDiemTongKetService service)
    {
        _service = service;
    }

    private string TraceId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;

    /// <summary>Bảng điểm tổng kết (DataScope; sinh viên chỉ thấy điểm đã khóa).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<DiemTongKetResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DanhSach([FromQuery] DiemTongKetQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DanhSachAsync(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<DiemTongKetResponse>>.Ok(data, null, TraceId));
    }

    /// <summary>Sinh viên xem điểm của mình (chỉ trả về khi điểm đã được khóa/công bố).</summary>
    [HttpGet("cua-toi")]
    [Authorize(Roles = VaiTro.SinhVien)]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CuaToi([FromQuery] string? maDot, CancellationToken cancellationToken)
    {
        var data = await _service.CuaToiAsync(maDot, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Dashboard điểm của một đợt: tiến độ chốt/khóa, điểm trung bình, xếp loại, theo doanh nghiệp.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardDiemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Dashboard([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.DashboardAsync(query.MaDot, cancellationToken);
        return Ok(ApiResponse<DashboardDiemResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xuất bảng điểm của đợt ra CSV (UTF-8 BOM để mở bằng Excel).</summary>
    [HttpGet("xuat-csv")]
    [Authorize(Roles = $"{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> XuatCsv([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var kq = await _service.XuatCsvAsync(query.MaDot, cancellationToken);
        return File(kq.NoiDung, kq.ContentType, kq.TenFile);
    }

    /// <summary>Thống kê điểm của đợt (chỉ đếm bản ghi ĐÃ KHÓA cho phân bố/trung bình).</summary>
    [HttpGet("thong-ke")]
    [ProducesResponseType(typeof(ApiResponse<ThongKeDiemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ThongKe([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var data = await _service.ThongKeAsync(query.MaDot, cancellationToken);
        return Ok(ApiResponse<ThongKeDiemResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Xuất bảng điểm tổng hợp của đợt ra Excel (.xlsx) theo các thành phần điểm động.</summary>
    [HttpGet("xuat-excel")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.GiaoVu},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> XuatExcel([FromQuery] DashboardDiemQuery query, CancellationToken cancellationToken)
    {
        var kq = await _service.XuatExcelAsync(query.MaDot, cancellationToken);
        return File(kq.NoiDung, kq.ContentType, kq.TenFile);
    }

    /// <summary>GV thành viên hội đồng nhập điểm blind 0–10 cho một bản ghi điểm.</summary>
    [HttpPut("{maDiem}/diem-hoi-dong")]
    [Authorize(Roles = VaiTro.GiangVien)]
    [ProducesResponseType(typeof(ApiResponse<DiemHoiDongTrangThaiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> NhapDiemHoiDong(
        string maDiem,
        [FromBody] NhapDiemHoiDongRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.NhapDiemHoiDongAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemHoiDongTrangThaiResponse>.Ok(data, "Đã lưu điểm hội đồng.", TraceId));
    }

    /// <summary>Xem trạng thái nhập điểm hội đồng (GV thành viên xem blind; điều phối xem chi tiết).</summary>
    [HttpGet("{maDiem}/diem-hoi-dong")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.TrungBoMon},{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemHoiDongTrangThaiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> XemDiemHoiDong(string maDiem, CancellationToken cancellationToken)
    {
        var data = await _service.XemDiemHoiDongAsync(maDiem, cancellationToken);
        return Ok(ApiResponse<DiemHoiDongTrangThaiResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Chi tiết một bản ghi điểm tổng kết.</summary>
    [HttpGet("{maDiem}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChiTiet(string maDiem, CancellationToken cancellationToken)
    {
        var data = await _service.ChiTietAsync(maDiem, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, null, TraceId));
    }

    /// <summary>Giảng viên phụ trách chốt điểm tổng kết cho một phiên (cần đủ 2 phiếu đã chấm).</summary>
    [HttpPost("chot")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Chot([FromBody] ChotDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.ChotAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<DiemTongKetResponse>.Ok(data, "Đã chốt điểm tổng kết.", TraceId));
    }

    /// <summary>Giảng viên ghi đè điểm tổng kết (bắt buộc lý do) — audit GHI_DE.</summary>
    [HttpPatch("{maDiem}/dieu-chinh")]
    [Authorize(Roles = $"{VaiTro.GiangVien},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DieuChinh(string maDiem, [FromBody] DieuChinhDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.DieuChinhAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã cập nhật điều chỉnh điểm.", TraceId));
    }

    /// <summary>Trưởng khoa/Admin khóa (công bố) điểm tổng kết — audit KHOA_DIEM.</summary>
    [HttpPatch("{maDiem}/khoa")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Khoa(string maDiem, [FromBody] KhoaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.KhoaAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã khóa/công bố điểm.", TraceId));
    }

    /// <summary>Nhập điểm thành phần tùy chỉnh theo loại người chấm (Đợt 3A; hội đồng dùng đường riêng ở 3B).</summary>
    [HttpPut("{maDiem}/thanh-phan/{maThanhPhan}")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> NhapThanhPhan(
        string maDiem,
        string maThanhPhan,
        [FromBody] NhapThanhPhanRequest request,
        CancellationToken cancellationToken)
    {
        var data = await _service.NhapThanhPhanAsync(maDiem, maThanhPhan, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã lưu điểm thành phần.", TraceId));
    }

    /// <summary>Trưởng khoa/Admin mở khóa điểm (để sửa/chốt lại) — audit MO_HAN.</summary>
    [HttpPatch("{maDiem}/mo-khoa")]
    [Authorize(Roles = $"{VaiTro.LanhDaoKhoa},{VaiTro.Admin}")]
    [ProducesResponseType(typeof(ApiResponse<DiemTongKetResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> MoKhoa(string maDiem, [FromBody] KhoaDiemRequest request, CancellationToken cancellationToken)
    {
        var data = await _service.MoKhoaAsync(maDiem, request, cancellationToken);
        return Ok(ApiResponse<DiemTongKetResponse>.Ok(data, "Đã mở khóa điểm.", TraceId));
    }
}
