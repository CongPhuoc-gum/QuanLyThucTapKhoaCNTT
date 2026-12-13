namespace Ojt.Domain.Entities;

/// <summary>Bảng phien_ojt — phiên thực tập của một sinh viên trong một đợt (P3.1).</summary>
public class PhienOjt : BaseEntity, IDeleteAuditable
{
    /// <summary>Đợt thực tập (FK dot_ojt).</summary>
    public string MaDot { get; set; } = string.Empty;

    /// <summary>Sinh viên (FK sinh_vien). Mỗi SV chỉ có tối đa 1 phiên chính trong đợt (partial unique).</summary>
    public string MaSinhVien { get; set; } = string.Empty;

    /// <summary>TRUE = phiên chính tính điểm; phiên phụ không vào công thức điểm tổng.</summary>
    public bool LaPhienChinh { get; set; } = true;

    /// <summary>Đơn SV cho phép tạo phiên phụ (FK don_sv — thêm ở Đợt 2B, Đợt 2A chỉ có cột NULL).</summary>
    public string? MaDonSv { get; set; }

    /// <summary>Doanh nghiệp tiếp nhận (FK doanh_nghiep).</summary>
    public string MaDoanhNghiep { get; set; } = string.Empty;

    /// <summary>Mentor tại doanh nghiệp (FK nhan_vien_dn).</summary>
    public string? MaNhanVien { get; set; }

    /// <summary>Giảng viên hướng dẫn (FK giang_vien).</summary>
    public string? MaGiangVien { get; set; }

    /// <summary>Hồ sơ ứng tuyển nguồn (FK ho_so_ung_tuyen).</summary>
    public string? MaHoSoUngTuyen { get; set; }

    public string? ViTriThucTap { get; set; }
    public DateOnly? NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiPhienOjt.DangThucTap;

    public string? LyDoNghi { get; set; }
    public DateOnly? NgayNghi { get; set; }
    public string? NguoiXacNhan { get; set; }
    public string? GhiChu { get; set; }

    public DotOjt? DotOjt { get; set; }
    public SinhVien? SinhVien { get; set; }
    public DoanhNghiep? DoanhNghiep { get; set; }
    public NhanVienDn? NhanVien { get; set; }
    public GiangVien? GiangVien { get; set; }
}
