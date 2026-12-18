namespace Ojt.Application.Companies.Dtos;

/// <summary>Một dòng thống kê hoạt động của một doanh nghiệp trong một đợt cụ thể.</summary>
public class ThongKeDnTheoDotItem
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;

    /// <summary>Số bài tuyển dụng của DN thuộc đợt (theo đợt phát hành bài).</summary>
    public int SoBaiTuyenDung { get; set; }

    /// <summary>Số hồ sơ ứng tuyển vào các bài của đợt.</summary>
    public int SoHoSoUngTuyen { get; set; }

    /// <summary>Số phiên thực tập của DN trong đợt.</summary>
    public int SoPhienThucTap { get; set; }

    /// <summary>Điểm trung bình phiếu DN chấm quá trình (thang 100) của các phiên trong đợt; null khi chưa có phiếu đã chấm.</summary>
    public decimal? DiemTrungBinhDn { get; set; }

    /// <summary>Số phiếu DN đã chấm (trừ trạng thái ChưaCham).</summary>
    public int SoPhieuDnDaCham { get; set; }
}

/// <summary>Thống kê doanh nghiệp theo một đợt thực tập.</summary>
public class ThongKeDnTheoDotResponse
{
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public int TongSoBaiTuyenDung { get; set; }
    public int TongSoPhienThucTap { get; set; }
    public List<ThongKeDnTheoDotItem> DoanhNghieps { get; set; } = new();
}
