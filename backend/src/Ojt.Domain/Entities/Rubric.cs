namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng bo_rubric — bộ tiêu chí chấm điểm của một đợt thực tập (P4.1).
/// Mỗi bộ chỉ dùng cho một loại: <c>DN</c> (doanh nghiệp chấm quá trình) hoặc
/// <c>GV</c> (giảng viên chấm sản phẩm). Tổng trọng số các tiêu chí phải bằng 100.
/// <c>MaDot = null</c> là mẫu chuẩn Trưởng bộ môn tạo sẵn để chọn gắn vào đợt lúc Tạo đợt
/// (nhân bản sang đợt, không chấm trực tiếp bằng bộ mẫu).
/// </summary>
public class BoRubric : BaseEntity, IDeleteAuditable
{
    /// <summary>Đợt thực tập (FK dot_ojt); null = mẫu chuẩn chưa gắn đợt.</summary>
    public string? MaDot { get; set; }

    /// <summary>DN / GV (CHECK constraint bảng bo_rubric).</summary>
    public string Loai { get; set; } = Constants.LoaiRubric.DoanhNghiep;

    public string TenBo { get; set; } = string.Empty;
    public string? MoTa { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiBoRubric.DangHoatDong;

    /// <summary>Người tạo bộ rubric (FK nguoi_dung).</summary>
    public string? NguoiTao { get; set; }

    public DotOjt? DotOjt { get; set; }
    public ICollection<TieuChiRubric> TieuChis { get; set; } = new List<TieuChiRubric>();
}

/// <summary>Bảng tieu_chi_rubric — từng tiêu chí trong bộ rubric (P4.1).</summary>
public class TieuChiRubric : BaseEntity, IDeleteAuditable
{
    /// <summary>Bộ rubric chứa tiêu chí (FK bo_rubric).</summary>
    public string MaBoRubric { get; set; } = string.Empty;

    public string TenTieuChi { get; set; } = string.Empty;
    public string? MoTa { get; set; }

    /// <summary>Trọng số (%) của tiêu chí, tổng các tiêu chí trong bộ = 100.</summary>
    public int TrongSo { get; set; }

    /// <summary>Thứ tự hiển thị khi chấm.</summary>
    public int ThuTu { get; set; }

    public BoRubric? BoRubric { get; set; }
}
