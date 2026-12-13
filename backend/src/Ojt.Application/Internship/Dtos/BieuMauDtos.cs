using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Tạo biểu mẫu (link ngoài) — giáo vụ/Admin quản danh mục.</summary>
public class TaoBieuMauRequest
{
    [Required(ErrorMessage = "Tên biểu mẫu không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên biểu mẫu tối đa 150 ký tự.")]
    public string TenBieuMau { get; set; } = string.Empty;

    /// <summary>KeHoach / NhatKy / BaoCao / DanhGiaDn / GiayGioiThieu.</summary>
    [Required(ErrorMessage = "Loại biểu mẫu không được để trống.")]
    public string Loai { get; set; } = string.Empty;

    [MaxLength(255, ErrorMessage = "Link biểu mẫu tối đa 255 ký tự.")]
    public string? FileUrl { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }

    public int ThuTu { get; set; }
}

public class SuaBieuMauRequest : TaoBieuMauRequest
{
}

public class BieuMauResponse
{
    public string MaBieuMau { get; set; } = string.Empty;
    public string TenBieuMau { get; set; } = string.Empty;
    public string Loai { get; set; } = string.Empty;
    public string? FileUrl { get; set; }
    public string? GhiChu { get; set; }
    public int ThuTu { get; set; }
    public DateTime NgayTao { get; set; }
}
