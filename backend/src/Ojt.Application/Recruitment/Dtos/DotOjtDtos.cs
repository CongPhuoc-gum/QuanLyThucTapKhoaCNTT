using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Bộ lọc danh sách đợt thực tập.</summary>
public class DotOjtQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? TrangThai { get; set; }
    public string? NamHoc { get; set; }
    public string? TuKhoa { get; set; }
}

/// <summary>Một thành phần điểm động của đợt (Đợt 2A chỉ lưu cấu hình).</summary>
public class ThanhPhanDiemItemRequest
{
    [Required(ErrorMessage = "Tên thành phần điểm không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên thành phần điểm tối đa 150 ký tự.")]
    public string TenThanhPhan { get; set; } = string.Empty;

    /// <summary>DoanhNghiep / GiangVienHD / HoiDong / TruongBoMon.</summary>
    [Required(ErrorMessage = "Loại người chấm không được để trống.")]
    public string LoaiNguoiCham { get; set; } = string.Empty;

    public int TrongSo { get; set; }
    public int? ThuTu { get; set; }
}

public class TaoDotOjtRequest
{
    /// <summary>Để trống thì service tự sinh từ học phần liên kết (xem MaHocPhan).</summary>
    [MaxLength(100, ErrorMessage = "Tên đợt tối đa 100 ký tự.")]
    public string TenDot { get; set; } = string.Empty;

    /// <summary>Học phần liên kết từ QLDT — BẮT BUỘC khi tạo đợt (học phần phải có mã QLDT); dùng để tự sinh TenDot khi trống.</summary>
    public string? MaHocPhan { get; set; }

    [Required(ErrorMessage = "Học kỳ không được để trống.")]
    [MaxLength(10, ErrorMessage = "Học kỳ tối đa 10 ký tự.")]
    public string HocKy { get; set; } = string.Empty;

    [Required(ErrorMessage = "Năm học không được để trống.")]
    [MaxLength(10, ErrorMessage = "Năm học tối đa 10 ký tự.")]
    public string NamHoc { get; set; } = string.Empty;

    public DateOnly NgayBatDau { get; set; }

    /// <summary>Ngày kết thúc học phần/đợt. Để trống khi tạo đợt thì mặc định = NgayBatDau + 5 tháng.</summary>
    public DateOnly? NgayKetThuc { get; set; }
    public DateOnly? HanUngTuyen { get; set; }
    public DateOnly? NgayChotDanhSach { get; set; }
    public DateOnly? NgayCongBoDiem { get; set; }

    /// <summary>Hạn nộp điểm cuối cùng của đợt; null thì service tự tính = NgayKetThuc + 1 tháng (cuối ngày giờ VN).</summary>
    public DateTime? HanNopDiem { get; set; }

    /// <summary>Tỉ lệ điểm doanh nghiệp (mặc định 30).</summary>
    public short TrongSoDiemDoanhNghiep { get; set; } = 30;

    /// <summary>Tỉ lệ điểm giảng viên (mặc định 70).</summary>
    public short TrongSoGiangVien { get; set; } = 70;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }

    /// <summary>Thành phần điểm động kèm khi tạo đợt; trống thì service sinh mặc định DN 30 + GVHD 70.</summary>
    public List<ThanhPhanDiemItemRequest>? ThanhPhanDiem { get; set; }

    /// <summary>Nhân bản bộ biểu mẫu chuẩn (PL.04–PL.07, BM.05) thành bản riêng của đợt; mặc định bật.</summary>
    public bool KemBieuMauChuan { get; set; } = true;
}

/// <summary>Body thay toàn bộ danh sách thành phần điểm của đợt (PUT).</summary>
public class LuuThanhPhanDiemRequest
{
    [Required(ErrorMessage = "Danh sách thành phần điểm không được để trống.")]
    public List<ThanhPhanDiemItemRequest> ThanhPhanDiem { get; set; } = new();
}

/// <summary>Một thành phần điểm của đợt trả về cho client.</summary>
public class ThanhPhanDiemResponse
{
    public string MaThanhPhanDiem { get; set; } = string.Empty;
    public string TenThanhPhan { get; set; } = string.Empty;
    public string LoaiNguoiCham { get; set; } = string.Empty;
    public int TrongSo { get; set; }
    public int ThuTu { get; set; }
}

public class SuaDotOjtRequest : TaoDotOjtRequest
{
}

public class DoiTrangThaiDotRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    public string TrangThai { get; set; } = string.Empty;
}

public class DotOjtResponse
{
    public string MaDot { get; set; } = string.Empty;
    public string TenDot { get; set; } = string.Empty;
    public string HocKy { get; set; } = string.Empty;
    public string NamHoc { get; set; } = string.Empty;
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public DateOnly? HanUngTuyen { get; set; }
    public DateOnly? NgayChotDanhSach { get; set; }
    public DateOnly? NgayCongBoDiem { get; set; }
    public DateTime? HanNopDiem { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public short TrongSoDiemDoanhNghiep { get; set; }
    public short TrongSoGiangVien { get; set; }
    public string? GhiChu { get; set; }
    public int SoBaiTuyenDung { get; set; }

    /// <summary>Học phần QLDT gắn với đợt (hiển thị đúng từ Danh mục học phần QLDT).</summary>
    public string? MaHocPhan { get; set; }
    public string? MaQldt { get; set; }
    public string? TenHocPhan { get; set; }
    public string? LoaiMon { get; set; }

    /// <summary>Số sinh viên đã đăng ký Học kỳ doanh nghiệp trong đợt.</summary>
    public int SoDangKyHocKyDoanhNghiep { get; set; }

    /// <summary>Số sinh viên đã đăng ký Thực tập tốt nghiệp trong đợt.</summary>
    public int SoDangKyThucTapTotNghiep { get; set; }

    public DateTime NgayTao { get; set; }
}
