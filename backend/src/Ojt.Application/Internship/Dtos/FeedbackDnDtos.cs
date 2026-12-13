using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Sinh viên đã hoàn thành phiên chính feedback về doanh nghiệp (mỗi phiên 1 feedback).</summary>
public class TaoFeedbackDnRequest
{
    [Required(ErrorMessage = "Phiên thực tập không được để trống.")]
    public string MaPhien { get; set; } = string.Empty;

    public int DiemHaiLong { get; set; }

    [MaxLength(500, ErrorMessage = "Nhận xét tối đa 500 ký tự.")]
    public string? NhanXet { get; set; }
}

public class FeedbackDnResponse
{
    public string MaFeedback { get; set; } = string.Empty;
    public string MaPhien { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? HoTenSinhVien { get; set; }
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? TenDoanhNghiep { get; set; }
    public int DiemHaiLong { get; set; }
    public string? NhanXet { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>Uy tín doanh nghiệp: tổng lượt + điểm trung bình + danh sách feedback mới nhất.</summary>
public class UyTinDoanhNghiepResponse
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public int SoLuong { get; set; }
    public decimal? DiemTrungBinh { get; set; }
    public List<FeedbackDnResponse> DanhSach { get; set; } = new();
}
