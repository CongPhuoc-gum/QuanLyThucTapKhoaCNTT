using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Scoring.Dtos;

/// <summary>Bộ lọc bộ rubric.</summary>
public class RubricQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }

    /// <summary>true = chỉ lấy mẫu chuẩn (chưa gắn đợt: ma_dot IS NULL); false = chỉ bộ đã gắn đợt; null = không lọc theo mẫu.</summary>
    public bool? MauChuan { get; set; }

    /// <summary>DN / GV.</summary>
    public string? Loai { get; set; }

    public string? TrangThai { get; set; }
}

/// <summary>Một tiêu chí trong bộ rubric (dùng khi tạo/sửa cả bộ).</summary>
public class TieuChiRubricRequest
{
    [Required(ErrorMessage = "Tên tiêu chí không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên tiêu chí tối đa 150 ký tự.")]
    public string TenTieuChi { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tiêu chí tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    /// <summary>Trọng số (%) của tiêu chí.</summary>
    public int TrongSo { get; set; }

    /// <summary>Thứ tự hiển thị (bỏ trống thì tự đánh theo thứ tự gửi lên).</summary>
    public int? ThuTu { get; set; }
}

/// <summary>Giáo vụ/Admin/TBM tạo bộ rubric kèm danh sách tiêu chí (tổng trọng số = 100).
/// Bỏ trống <c>MaDot</c> = tạo mẫu chuẩn để chọn gắn vào đợt lúc Tạo đợt.</summary>
public class TaoBoRubricRequest
{
    public string? MaDot { get; set; }

    /// <summary>DN (doanh nghiệp chấm quá trình) / GV (giảng viên chấm sản phẩm).</summary>
    [Required(ErrorMessage = "Loại rubric không được để trống.")]
    public string Loai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên bộ rubric không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên bộ rubric tối đa 150 ký tự.")]
    public string TenBo { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    /// <summary>DangHoatDong / NgungHoatDong (mặc định DangHoatDong).</summary>
    public string? TrangThai { get; set; }

    public List<TieuChiRubricRequest> TieuChis { get; set; } = new();
}

/// <summary>Sửa bộ rubric; nếu gửi <c>TieuChis</c> thì thay toàn bộ tiêu chí (chỉ khi chưa dùng).</summary>
public class SuaBoRubricRequest
{
    [Required(ErrorMessage = "Tên bộ rubric không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên bộ rubric tối đa 150 ký tự.")]
    public string TenBo { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public List<TieuChiRubricRequest>? TieuChis { get; set; }
}

/// <summary>Nhân bản bộ rubric từ một bộ có sẵn sang đợt (mặc định trạng thái Nháp để sửa trọng số).</summary>
public class NhanBanBoRubricRequest
{
    [Required(ErrorMessage = "Bộ rubric nguồn không được để trống.")]
    public string MaBoRubricNguon { get; set; } = string.Empty;

    /// <summary>Đợt đích; bỏ trống = nhân bản vào chính đợt của bộ nguồn (tạo bản nháp thứ hai).</summary>
    public string? MaDotDich { get; set; }

    /// <summary>Đặt tên mới cho bản nhân bản (bỏ trống = tên cũ + " (bản nháp)").</summary>
    [MaxLength(150, ErrorMessage = "Tên bộ rubric tối đa 150 ký tự.")]
    public string? TenBoMoi { get; set; }
}

/// <summary>Bật / tạm ngưng bộ rubric.</summary>
public class DoiTrangThaiBoRubricRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public string TrangThai { get; set; } = string.Empty;
}

public class TieuChiRubricResponse
{
    public string MaTieuChi { get; set; } = string.Empty;
    public string TenTieuChi { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public int TrongSo { get; set; }
    public int ThuTu { get; set; }
}

public class BoRubricResponse
{
    public string MaBoRubric { get; set; } = string.Empty;
    /// <summary>Null khi là mẫu chuẩn chưa gắn đợt.</summary>
    public string? MaDot { get; set; }
    public string? TenDot { get; set; }

    /// <summary>DN / GV.</summary>
    public string Loai { get; set; } = string.Empty;

    public string TenBo { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string? NguoiTao { get; set; }
    public List<TieuChiRubricResponse> TieuChis { get; set; } = new();
    public int TongTrongSo { get; set; }
    public int SoTieuChi { get; set; }

    /// <summary>Đã có phiếu chấm dùng bộ rubric này (không sửa/xoá được nữa).</summary>
    public bool DaSuDung { get; set; }

    public DateTime NgayTao { get; set; }
    public DateTime? NgaySua { get; set; }
}
