namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng danh_gia_thuc_tap — phiếu doanh nghiệp (mentor) chấm quá trình thực tập (P4.2).
/// Mỗi phiên thực tập chỉ có một phiếu (UNIQUE ma_phien).
/// </summary>
public class DanhGiaThucTap : BaseEntity, IDeleteAuditable
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaBoRubric { get; set; } = string.Empty;

    /// <summary>Nhân viên doanh nghiệp chấm (FK nhan_vien_dn).</summary>
    public string MaNhanVienCham { get; set; } = string.Empty;

    /// <summary>Điểm từng tiêu chí dạng JSON: [{maTieuChi, tenTieuChi, trongSo, diem}].</summary>
    public string? DiemChiTiet { get; set; }

    /// <summary>Điểm tổng 0–100 tính từ trọng số rubric (lưu sau khi chấm).</summary>
    public decimal DiemTong { get; set; }

    public string? NhanXet { get; set; }

    /// <summary>ChuaCham / DaCham / DaXacNhan.</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiDanhGia.ChuaCham;

    public DateTime? NgayCham { get; set; }

    public PhienOjt? PhienOjt { get; set; }
    public BoRubric? BoRubric { get; set; }
    public NhanVienDn? NhanVienCham { get; set; }
}

/// <summary>
/// Bảng danh_gia_san_pham — phiếu giảng viên hướng dẫn chấm sản phẩm/báo cáo (P4.3).
/// Mỗi phiên thực tập chỉ có một phiếu (UNIQUE ma_phien).
/// </summary>
public class DanhGiaSanPham : BaseEntity, IDeleteAuditable
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaBoRubric { get; set; } = string.Empty;

    /// <summary>Giảng viên chấm (FK giang_vien).</summary>
    public string MaGiangVienCham { get; set; } = string.Empty;

    /// <summary>Điểm từng tiêu chí dạng JSON: [{maTieuChi, tenTieuChi, trongSo, diem}].</summary>
    public string? DiemChiTiet { get; set; }

    /// <summary>Điểm tổng 0–100 tính từ trọng số rubric (lưu sau khi chấm).</summary>
    public decimal DiemTong { get; set; }

    public string? NhanXet { get; set; }

    /// <summary>ChuaCham / DaCham / DaXacNhan.</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiDanhGia.ChuaCham;

    public DateTime? NgayCham { get; set; }

    public PhienOjt? PhienOjt { get; set; }
    public BoRubric? BoRubric { get; set; }
    public GiangVien? GiangVienCham { get; set; }
}
