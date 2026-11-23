namespace Ojt.Application.Audit.Dtos;

/// <summary>Bộ lọc nhật ký hệ thống (P5.2).</summary>
public class NhatKyHeThongQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    /// <summary>Tên bảng nghiệp vụ (vd. phien_ojt, diem_tong_ket).</summary>
    public string? TenBang { get; set; }

    /// <summary>THEM / SUA / XOA / GHI_DE / MO_HAN / KHOA_DIEM.</summary>
    public string? HanhDong { get; set; }

    public string? MaNguoiDung { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }

    /// <summary>Tìm trong mô tả / mã bản ghi.</summary>
    public string? TuKhoa { get; set; }
}

public class NhatKyHeThongResponse
{
    public string MaNhatKy { get; set; } = string.Empty;
    public string? MaNguoiDung { get; set; }
    public string? EmailNguoiDung { get; set; }
    public string? HoTenNguoiDung { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string TenBang { get; set; } = string.Empty;
    public string MaBanGhi { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? GiaTriCu { get; set; }
    public string? GiaTriMoi { get; set; }
    public string? DiaChiIp { get; set; }
    public DateTime NgayTao { get; set; }
}
