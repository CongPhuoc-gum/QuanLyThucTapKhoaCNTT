using System.ComponentModel.DataAnnotations;
using Ojt.Domain.Constants;

namespace Ojt.Application.Companies.Dtos;

/// <summary>Một mẫu thư đã render sẵn tên DN/người gửi để frontend điền vào form.</summary>
public class MauThuItem
{
    public string MaMau { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
}

/// <summary>Danh sách mẫu thư cho một doanh nghiệp kèm email đích mặc định của DN.</summary>
public class MauThuTheoDoanhNghiepResponse
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? EmailDich { get; set; }
    public string? CanhBao { get; set; }
    public List<MauThuItem> DanhSachMau { get; set; } = new();
}

/// <summary>Gửi thư cho doanh nghiệp qua kênh HeThong (SMTP) hoặc MailCaNhan (mailto: phía trình duyệt).</summary>
public class GuiThuDoanhNghiepRequest
{
    [Required(ErrorMessage = "Doanh nghiệp không được để trống.")]
    public string MaDoanhNghiep { get; set; } = string.Empty;

    /// <summary>CamOnHopTac / CamOnTiepNhanSV / ThongBaoChung / TuyChinh.</summary>
    [Required(ErrorMessage = "Mẫu thư không được để trống.")]
    public string MauThu { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(255, ErrorMessage = "Tiêu đề tối đa 255 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung thư không được để trống.")]
    [MaxLength(4000, ErrorMessage = "Nội dung thư tối đa 4000 ký tự.")]
    public string NoiDung { get; set; } = string.Empty;

    /// <summary>Trống thì lấy EmailLienHe của DN.</summary>
    [MaxLength(150, ErrorMessage = "Email đích tối đa 150 ký tự.")]
    [EmailAddress(ErrorMessage = "Email đích không hợp lệ.")]
    public string? EmailDich { get; set; }

    /// <summary>HeThong / MailCaNhan.</summary>
    [Required(ErrorMessage = "Kênh gửi không được để trống.")]
    public string Kenh { get; set; } = string.Empty;
}

/// <summary>Kết quả một lần gửi thư (trạng thái là sự thật cuối cùng của lần gửi đó).</summary>
public class GuiThuDoanhNghiepResponse
{
    public string MaThu { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public string Kenh { get; set; } = string.Empty;
    public string EmailDich { get; set; } = string.Empty;
    public bool DaGuiMail { get; set; }
}

/// <summary>Gửi cùng một mẫu thư cho nhiều doanh nghiệp đã tick chọn (tự render tên DN/người gửi riêng từng DN).</summary>
public class GuiHangLoatThuDoanhNghiepRequest
{
    [Required(ErrorMessage = "Chọn ít nhất một doanh nghiệp.")]
    [MinLength(1, ErrorMessage = "Chọn ít nhất một doanh nghiệp.")]
    public List<string> MaDoanhNghips { get; set; } = new();

    /// <summary>CamOnHopTac / CamOnTiepNhanSV / ThongBaoChung / TuyChinh.</summary>
    [Required(ErrorMessage = "Mẫu thư không được để trống.")]
    public string MauThu { get; set; } = string.Empty;

    /// <summary>Để trống = dùng tiêu đề mẫu đã render riêng cho từng DN.</summary>
    [MaxLength(255, ErrorMessage = "Tiêu đề tối đa 255 ký tự.")]
    public string? TieuDe { get; set; }

    /// <summary>Để trống = dùng nội dung mẫu đã render riêng cho từng DN.</summary>
    [MaxLength(4000, ErrorMessage = "Nội dung thư tối đa 4000 ký tự.")]
    public string? NoiDung { get; set; }

    /// <summary>Batch luôn gửi qua kênh HeThong (SMTP hệ thống).</summary>
    public string Kenh { get; set; } = KenhGuiThu.HeThong;
}

public class KetQuaThuHangLoatItem
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? EmailDich { get; set; }
    public bool ThanhCong { get; set; }
    public bool DaGuiMail { get; set; }
    public string? TrangThai { get; set; }
    public string? Loi { get; set; }
}

public class GuiHangLoatThuDoanhNghiepResponse
{
    public int TongSo { get; set; }
    public int SoThanhCong { get; set; }
    public int SoDaGuiMail { get; set; }
    public int SoLoi { get; set; }
    public List<KetQuaThuHangLoatItem> KetQua { get; set; } = new();
}

/// <summary>Một dòng lịch sử thư đã gửi cho doanh nghiệp.</summary>
public class LichSuThuDnResponse
{
    public string MaThu { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? TenDoanhNghiep { get; set; }
    public string MaNguoiGui { get; set; } = string.Empty;
    public string TenNguoiGui { get; set; } = string.Empty;
    public string? ChucVuNguoiGui { get; set; }
    public string EmailDich { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string Kenh { get; set; } = string.Empty;
    public string MauThu { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public DateTime NgayGui { get; set; }
}
