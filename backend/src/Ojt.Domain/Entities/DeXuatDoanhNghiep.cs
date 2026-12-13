namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng de_xuat_doanh_nghiep — giảng viên/giáo vụ đề xuất doanh nghiệp mới;
/// trưởng bộ môn/trưởng khoa duyệt, giáo vụ tạo bản ghi doanh_nghiep và cấp tài khoản HR/Mentor.
/// </summary>
public class DeXuatDoanhNghiep : BaseEntity, IDeleteAuditable
{
    public string MaNguoiDeXuat { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;

    /// <summary>Mã số thuế đã chuẩn hoá (bỏ khoảng trắng/gạch nối) khi lưu.</summary>
    public string MaSoThue { get; set; } = string.Empty;

    public string? DiaChi { get; set; }
    public string? EmailLienHe { get; set; }
    public string? DienThoaiLienHe { get; set; }
    public string? NguoiLienHe { get; set; }
    public string? Website { get; set; }

    public string HoTenHr { get; set; } = string.Empty;
    public string EmailHr { get; set; } = string.Empty;
    public string? DienThoaiHr { get; set; }

    public string? HoTenMentor { get; set; }

    /// <summary>Email mentor có thể trống — khi đó mentor chỉ là hồ sơ chưa đăng nhập được.</summary>
    public string? EmailMentor { get; set; }

    public string? DienThoaiMentor { get; set; }
    public int? SoSvDuKien { get; set; }
    public string? GhiChu { get; set; }

    /// <summary>ChoDuyet / DaDuyet / DaTuChoi (CHECK constraint bảng de_xuat_doanh_nghiep).</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiDeXuatDoanhNghiep.ChoDuyet;

    public string? MaNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTuChoi { get; set; }

    /// <summary>Doanh nghiệp được tạo/gắn từ đề xuất này (unique partial, mỗi DN tối đa 1 đề xuất).</summary>
    public string? MaDoanhNghiep { get; set; }

    public NguoiDung? NguoiDeXuat { get; set; }
    public NguoiDung? NguoiDuyet { get; set; }
    public DoanhNghiep? DoanhNghiep { get; set; }
}
