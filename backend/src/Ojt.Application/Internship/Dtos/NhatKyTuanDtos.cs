using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

/// <summary>Bộ lọc nhật ký tuần.</summary>
public class NhatKyTuanQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaPhien { get; set; }
    public int? Tuan { get; set; }
    public string? TrangThaiDuyet { get; set; }
}

/// <summary>Sinh viên nộp nhật ký tuần (P3.2).</summary>
public class TaoNhatKyTuanRequest
{
    [Required(ErrorMessage = "Phiên thực tập không được để trống.")]
    public string MaPhien { get; set; } = string.Empty;

    /// <summary>Tuần thực tập 1–20.</summary>
    public int Tuan { get; set; }

    [Required(ErrorMessage = "Nội dung công việc không được để trống.")]
    [MaxLength(2000, ErrorMessage = "Nội dung công việc tối đa 2000 ký tự.")]
    public string NoiDungCongViec { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Thành tích tối đa 1000 ký tự.")]
    public string? ThanhTichDuoc { get; set; }

    [MaxLength(1000, ErrorMessage = "Vấn đề khó khăn tối đa 1000 ký tự.")]
    public string? VanDeKhoKhan { get; set; }

    [MaxLength(1000, ErrorMessage = "Kế hoạch tuần sau tối đa 1000 ký tự.")]
    public string? KeHoachTuanSau { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file tối đa 255 ký tự.")]
    public string? UrlFileKy { get; set; }
}

/// <summary>Sửa nhật ký (chỉ khi chưa được duyệt hoặc bị trả về).</summary>
public class SuaNhatKyTuanRequest
{
    [Required(ErrorMessage = "Nội dung công việc không được để trống.")]
    [MaxLength(2000, ErrorMessage = "Nội dung công việc tối đa 2000 ký tự.")]
    public string NoiDungCongViec { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Thành tích tối đa 1000 ký tự.")]
    public string? ThanhTichDuoc { get; set; }

    [MaxLength(1000, ErrorMessage = "Vấn đề khó khăn tối đa 1000 ký tự.")]
    public string? VanDeKhoKhan { get; set; }

    [MaxLength(1000, ErrorMessage = "Kế hoạch tuần sau tối đa 1000 ký tự.")]
    public string? KeHoachTuanSau { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file tối đa 255 ký tự.")]
    public string? UrlFileKy { get; set; }
}

/// <summary>Mentor tại doanh nghiệp duyệt nhật ký (P3.3).</summary>
public class DuyetNhatKyRequest
{
    public bool Duyet { get; set; }

    /// <summary>Điểm đánh giá 1–10 (bắt buộc khi duyệt).</summary>
    public short? DanhGia { get; set; }

    [MaxLength(500, ErrorMessage = "Nhận xét tối đa 500 ký tự.")]
    public string? NhanXet { get; set; }
}

/// <summary>Giảng viên duyệt thay mentor khi quá hạn 7 ngày.</summary>
public class DuyetThayNhatKyRequest
{
    /// <summary>Điểm đánh giá 1–10 (bắt buộc khi duyệt thay).</summary>
    public short? DanhGia { get; set; }

    [Required(ErrorMessage = "Lý do duyệt thay không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do duyệt thay tối đa 500 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}

/// <summary>Giảng viên đánh giá tổng hợp nhật ký (không duyệt lại).</summary>
public class DanhGiaGiangVienRequest
{
    /// <summary>Điểm đánh giá 1–10.</summary>
    public short DanhGia { get; set; }

    [MaxLength(500, ErrorMessage = "Nhận xét tối đa 500 ký tự.")]
    public string? NhanXet { get; set; }
}

public class NhatKyTuanResponse
{
    public string MaNhatKy { get; set; } = string.Empty;
    public string MaPhien { get; set; } = string.Empty;
    public int Tuan { get; set; }
    public DateTime? NgayNop { get; set; }
    public string? NoiDungCongViec { get; set; }
    public string? ThanhTichDuoc { get; set; }
    public string? VanDeKhoKhan { get; set; }
    public string? KeHoachTuanSau { get; set; }
    public string? UrlFileKy { get; set; }

    /// <summary>Có file đính kèm thật (ảnh/PDF) hay không + tên file.</summary>
    public bool CoFileDinhKem { get; set; }
    public string? TenFileDinhKem { get; set; }

    public string TrangThaiDuyet { get; set; } = string.Empty;
    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public short? DanhGiaMentor { get; set; }
    public string? NhanXetMentor { get; set; }
    public short? DanhGiaGiangVien { get; set; }
    public string? NhanXetGiangVien { get; set; }
    public bool LaDuyetThay { get; set; }
    public string? LyDoDuyetThay { get; set; }

    public string? MaSinhVien { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }

    public DateTime NgayTao { get; set; }
}

/// <summary>Nội dung file đính kèm nhật ký để controller trả tải xuống/xem.</summary>
public class FileNhatKyResult
{
    public required byte[] DuLieu { get; init; }
    public required string TenFile { get; init; }
    public required string ContentType { get; init; }
}
