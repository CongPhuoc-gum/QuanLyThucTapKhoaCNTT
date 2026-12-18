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

    /// <summary>Đợt sở hữu (chỉ khi nhân bản từ mẫu chuẩn); trống = mẫu chuẩn dùng chung.</summary>
    [MaxLength(36, ErrorMessage = "Mã đợt tối đa 36 ký tự.")]
    public string? MaDot { get; set; }

    /// <summary>Mục biểu mẫu (HKDN/TTTN/TTCM…); trống = dùng cho mọi mục.</summary>
    [MaxLength(36, ErrorMessage = "Mã mục tối đa 36 ký tự.")]
    public string? MaMuc { get; set; }
}

/// <summary>Tạo/sửa mục biểu mẫu (GiáoVu/Admin); tạo mục mới khi Khoa có loại đợt mới (TTTN, TTCM…).</summary>
public class MucBieuMauRequest
{
    [Required(ErrorMessage = "Tên mục không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên mục tối đa 150 ký tự.")]
    public string TenMuc { get; set; } = string.Empty;

    /// <summary>Loại học phần tương ứng (HocKyDoanhNghiep / ThucTapTotNghiep / TTCM…); trống = không gắn.</summary>
    [MaxLength(30, ErrorMessage = "Loại môn tối đa 30 ký tự.")]
    public string? LoaiMon { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }

    public int ThuTu { get; set; }
}

public class MucBieuMauResponse
{
    public string MaMuc { get; set; } = string.Empty;
    public string TenMuc { get; set; } = string.Empty;
    public string? LoaiMon { get; set; }
    public string? MoTa { get; set; }
    public int ThuTu { get; set; }
    public DateTime NgayTao { get; set; }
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

    /// <summary>Đợt sở hữu; null = mẫu chuẩn dùng chung.</summary>
    public string? MaDot { get; set; }

    /// <summary>Mục biểu mẫu; null = dùng cho mọi mục.</summary>
    public string? MaMuc { get; set; }

    public string? TenMuc { get; set; }

    /// <summary>Tên file đã tải lên (null nếu chỉ có link ngoài).</summary>
    public string? TenFile { get; set; }

    public string? ContentType { get; set; }

    public long? KichThuoc { get; set; }

    /// <summary>Có file tải lên trong hệ thống (bấm tải qua endpoint file thay vì mở link ngoài).</summary>
    public bool CoFile { get; set; }

    public DateTime NgayTao { get; set; }
}

/// <summary>Nội dung file biểu mẫu để controller trả tải xuống.</summary>
public class FileBieuMauResult
{
    public required byte[] DuLieu { get; init; }
    public required string TenFile { get; init; }
    public required string ContentType { get; init; }
}

/// <summary>Kết quả nhân bản bộ biểu mẫu chuẩn cho một đợt.</summary>
public class CloneBieuMauChuanResponse
{
    public string MaDot { get; set; } = string.Empty;

    /// <summary>Số biểu mẫu vừa nhân bản cho đợt.</summary>
    public int DaNhanBan { get; set; }

    /// <summary>Số biểu mẫu chuẩn đã có sẵn trong đợt (bỏ qua, không nhân trùng).</summary>
    public int DaCoSan { get; set; }
}
