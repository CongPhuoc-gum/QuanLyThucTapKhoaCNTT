namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng yeu_cau_them_slot — bộ môn xin doanh nghiệp mở thêm chỉ tiêu cho một bài tuyển dụng (Đợt 2B).
/// </summary>
public class YeuCauThemSlot : BaseEntity, IDeleteAuditable
{
    public string MaBai { get; set; } = string.Empty;

    /// <summary>Đợt của bài tuyển dụng (lưu từ bai khi gửi yêu cầu).</summary>
    public string MaDot { get; set; } = string.Empty;

    public string MaNguoiGui { get; set; } = string.Empty;

    /// <summary>Số lượng đề nghị DN mở thêm (CHECK > 0).</summary>
    public int SoLuongCanThem { get; set; }

    public string? GhiChu { get; set; }

    /// <summary>ChoPhanHoi / DaChapNhan / DaTuChoi (CHECK constraint).</summary>
    public string TrangThai { get; set; } = Constants.TrangThaiYeuCauThemSlot.ChoPhanHoi;

    /// <summary>Số slot DN thực tế mở thêm khi chấp nhận (> 0); NULL khi chưa/chưa chấp nhận.</summary>
    public int? SoLuongThemThucTe { get; set; }

    public string? LyDoTuChoi { get; set; }
    public string? MaNguoiPhanHoi { get; set; }
    public DateTime? NgayPhanHoi { get; set; }

    public BaiTuyenDung? BaiTuyenDung { get; set; }
    public DotOjt? DotOjt { get; set; }
    public NguoiDung? NguoiGui { get; set; }
    public NguoiDung? NguoiPhanHoi { get; set; }
}
