namespace Ojt.Application.Companies.Dtos;

/// <summary>Thông tin rút gọn của doanh nghiệp để đổ vào ô chọn (tạo phiên, import Excel).</summary>
public class DoanhNghiepLookupResponse
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? MaSoThue { get; set; }
    public string? DiaChiTruSo { get; set; }
    public string? LoaiDoanhNghiep { get; set; }
    public string? TrangThai { get; set; }

    /// <summary>Điểm uy tín DN = TB feedback của SV (làm tròn 2), null khi chưa có feedback.</summary>
    public decimal? DiemUyTin { get; set; }

    /// <summary>Số lượt feedback đã nhận.</summary>
    public int SoFeedback { get; set; }
}
