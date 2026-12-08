namespace Ojt.Application.Public;

/// <summary>Số liệu tổng quan hiển thị trên trang chủ công khai (không chứa dữ liệu cá nhân).</summary>
public class TongQuanCongKhaiResponse
{
    public int SoSinhVien { get; set; }
    public int SoDoanhNghiep { get; set; }
    public int SoDotDangMo { get; set; }
    public int SoBaiDangTuyen { get; set; }
}

/// <summary>Đợt thực tập đang mở/đang diễn ra hiển thị công khai.</summary>
public class DotOjtCongKhaiResponse
{
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public string HocKy { get; set; } = string.Empty;
    public string NamHoc { get; set; } = string.Empty;
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public DateOnly? HanUngTuyen { get; set; }
    public DateOnly? NgayBatDauThucTap { get; set; }
    public DateOnly? NgayKetThucThucTap { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public int SoBaiTuyenDung { get; set; }
}

/// <summary>Bài tuyển dụng thực tập đã duyệt, còn chỉ tiêu và còn hạn — hiển thị công khai.</summary>
public class BaiTuyenDungCongKhaiResponse
{
    public string MaBai { get; set; } = string.Empty;
    public string TenViTri { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? LinhVuc { get; set; }
    public string? DiaDiem { get; set; }
    public string? LoaiHinhLamViec { get; set; }
    public string? MucHoTro { get; set; }
    public int SoLuong { get; set; }
    public int SoLuongConLai { get; set; }
    public DateOnly? HanNopUngTuyen { get; set; }
    public string TenDot { get; set; } = string.Empty;
    public DateTime NgayTao { get; set; }
    public string? AnhLogo { get; set; }
}
