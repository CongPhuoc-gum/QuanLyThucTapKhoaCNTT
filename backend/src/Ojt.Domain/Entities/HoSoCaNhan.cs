namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng ho_so_ca_nhan — CV do sinh viên tự tạo, dùng để nộp vào bài tuyển dụng.
/// Một sinh viên có nhiều hồ sơ; mỗi lần ứng tuyển chọn 1 hồ sơ.
/// Kỹ năng / kinh nghiệm / chứng chỉ chọn từ hồ sơ cá nhân, lưu dạng JSON mảng mã.
/// </summary>
public class HoSoCaNhan : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;

    /// <summary>Tên hồ sơ, ví dụ "CV Backend .NET".</summary>
    public string TieuDe { get; set; } = string.Empty;

    public string? ViTriMongMuon { get; set; }

    /// <summary>Thư giới thiệu gửi doanh nghiệp.</summary>
    public string? ThuGioiThieu { get; set; }

    /// <summary>Đường dẫn file CV (PDF Drive/OneDrive...) — không upload nhị phân.</summary>
    public string? UrlFileCv { get; set; }

    /// <summary>Mảng JSON mã kỹ năng (ky_nang.ma_ky_nang) đính kèm hồ sơ.</summary>
    public string KyNangJson { get; set; } = "[]";

    /// <summary>Mảng JSON mã kinh nghiệm (kinh_nghiem.ma_kinh_nghiem).</summary>
    public string KinhNghiemJson { get; set; } = "[]";

    /// <summary>Mảng JSON mã chứng chỉ (chung_chi_ngoai_ngu.ma_chung_chi).</summary>
    public string ChungChiJson { get; set; } = "[]";

    public SinhVien? SinhVien { get; set; }
}
