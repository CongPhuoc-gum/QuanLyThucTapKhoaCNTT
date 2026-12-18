using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Một sinh viên trong danh sách phân công của đợt (kèm nhóm đã có việc/đang xử lý/chưa có việc).</summary>
public class PhanCongSinhVienItem
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? Email { get; set; }

    /// <summary>DaCoViec / DangXuLy / ChuaCoViec.</summary>
    public string Nhom { get; set; } = string.Empty;
}

public class PhanCongSinhVienResponse
{
    public List<PhanCongSinhVienItem> DaCoViec { get; set; } = new();
    public List<PhanCongSinhVienItem> DangXuLy { get; set; } = new();
    public List<PhanCongSinhVienItem> ChuaCoViec { get; set; } = new();
}

/// <summary>Một tin tuyển dụng đủ/không đủ điều kiện random chốt danh sách.</summary>
public class TinRandomItem
{
    public string MaBai { get; set; } = string.Empty;
    public string TenViTri { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public int SoLuongConLai { get; set; }
    public bool CanPhongVan { get; set; }

    /// <summary>Đợt phát hành của bài (bài dùng chung mọi đợt — chỉ để hiển thị nguồn gốc).</summary>
    public string? TenDot { get; set; }
}

public class TinRandomResponse
{
    /// <summary>Tin không phỏng vấn còn slot của DN đang hợp tác — đủ điều kiện random.</summary>
    public List<TinRandomItem> DuDieuKien { get; set; } = new();

    /// <summary>Tin không phỏng vấn đã hết slot (để xin DN mở thêm chỉ tiêu).</summary>
    public List<TinRandomItem> DaHetSlotKhongPV { get; set; } = new();
}

public class RandomPreviewRequest
{
    /// <summary>Trống = mọi tin đủ điều kiện; có khai thì chỉ xét các tin đó (tin không đủ điều kiện vào boQua).</summary>
    public List<string>? MaCacBai { get; set; }
}

public class RandomAssignmentItem
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;
    public string TenViTri { get; set; } = string.Empty;
    public string TenDn { get; set; } = string.Empty;
}

public class RandomChuaPhanDuocItem
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
}

public class RandomBoQuaItem
{
    public string MaBai { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
}

public class RandomPreviewResponse
{
    public List<RandomAssignmentItem> Assignments { get; set; } = new();
    public List<RandomChuaPhanDuocItem> ChuaPhanDuoc { get; set; } = new();
    public List<RandomBoQuaItem> BoQua { get; set; } = new();
}

public class RandomConfirmItem
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;
}

public class RandomConfirmRequest
{
    public List<RandomConfirmItem> Assignments { get; set; } = new();
}

public class RandomThatBaiItem
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
}

public class RandomConfirmResponse
{
    public int DaTao { get; set; }
    public List<RandomThatBaiItem> ThatBai { get; set; } = new();
}

/// <summary>Bộ môn gửi yêu cầu DN mở thêm chỉ tiêu cho một tin tuyển dụng.</summary>
public class TaoYeuCauThemSlotRequest
{
    public int SoLuongCanThem { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>HR phản hồi yêu cầu mở thêm chỉ tiêu.</summary>
public class PhanHoiYeuCauRequest
{
    public bool ChapNhan { get; set; }

    /// <summary>Số slot thực tế mở thêm khi chấp nhận (bắt buộc > 0).</summary>
    public int? SoLuongThem { get; set; }

    /// <summary>Lý do từ chối (bắt buộc khi từ chối).</summary>
    [MaxLength(500, ErrorMessage = "Lý do tối đa 500 ký tự.")]
    public string? LyDo { get; set; }
}

public class YeuCauThemSlotResponse
{
    public string MaYeuCau { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;
    public string? TenViTri { get; set; }
    public string? TenDoanhNghiep { get; set; }
    public string MaDot { get; set; } = string.Empty;
    public int SoLuongCanThem { get; set; }
    public string? GhiChu { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public int? SoLuongThemThucTe { get; set; }
    public string? LyDoTuChoi { get; set; }
    public string? MaNguoiGui { get; set; }
    public string? MaNguoiPhanHoi { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>Một phân công GVHD trong xem trước random GVHD.</summary>
public class GanGvhdItem
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTenSv { get; set; } = string.Empty;
    public string MaGiangVien { get; set; } = string.Empty;
    public string TenGiangVien { get; set; } = string.Empty;
}

public class GvhdChuaPhanDuocItem
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string HoTenSv { get; set; } = string.Empty;
}

public class GvhdPreviewResponse
{
    public List<GanGvhdItem> Assignments { get; set; } = new();
    public List<GvhdChuaPhanDuocItem> ChuaPhanDuoc { get; set; } = new();
}

public class GanGvhdConfirmItem
{
    public string MaPhien { get; set; } = string.Empty;
    public string MaGiangVien { get; set; } = string.Empty;
}

public class GvhdConfirmRequest
{
    public List<GanGvhdConfirmItem> Assignments { get; set; } = new();
}

public class GvhdThatBaiItem
{
    public string MaPhien { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
}

public class GvhdConfirmResponse
{
    public int DaGan { get; set; }
    public List<GvhdThatBaiItem> ThatBai { get; set; } = new();
}
