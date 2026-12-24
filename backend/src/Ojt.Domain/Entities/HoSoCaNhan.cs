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

    /// <summary>Đường dẫn file CV bên ngoài (Drive/OneDrive...) — giữ cho dữ liệu cũ.</summary>
    public string? UrlFileCv { get; set; }

    /// <summary>Link hồ sơ năng lực số (cách tạo CV thứ 2, giữ song song file PDF/nội dung web).</summary>
    public string? UrlHoSoNangLucSo { get; set; }

    /// <summary>Tên file PDF gốc do sinh viên tải lên.</summary>
    public string? TenFileCv { get; set; }

    /// <summary>MIME type của file CV đã tải lên (application/pdf).</summary>
    public string? LoaiFileCv { get; set; }

    /// <summary>Kích thước file CV (byte).</summary>
    public int? KichThuocFileCv { get; set; }

    /// <summary>
    /// Nội dung file PDF (bytea). Không trả ra API; tải qua endpoint riêng
    /// để không làm nặng danh sách hồ sơ.
    /// </summary>
    public byte[]? DuLieuFileCv { get; set; }

    /// <summary>Object key trên MinIO/S3 khi dùng object storage (null khi lưu bytea trong DB).</summary>
    public string? FileKey { get; set; }

    /// <summary>Mảng JSON mã kỹ năng (ky_nang.ma_ky_nang) đính kèm hồ sơ.</summary>
    public string KyNangJson { get; set; } = "[]";

    /// <summary>Mảng JSON mã kinh nghiệm (kinh_nghiem.ma_kinh_nghiem).</summary>
    public string KinhNghiemJson { get; set; } = "[]";

    /// <summary>Mảng JSON mã chứng chỉ (chung_chi_ngoai_ngu.ma_chung_chi).</summary>
    public string ChungChiJson { get; set; } = "[]";

    public SinhVien? SinhVien { get; set; }
}
