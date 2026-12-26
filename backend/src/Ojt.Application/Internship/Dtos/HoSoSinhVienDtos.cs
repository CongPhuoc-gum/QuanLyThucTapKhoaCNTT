using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Internship.Dtos;

// ---------------------------------------------------------------------------
// P3.7a — Chứng chỉ ngoại ngữ
// ---------------------------------------------------------------------------
public class ChungChiQuery
{
    /// <summary>Chỉ quản lý mới được truyền; sinh viên luôn xem hồ sơ của mình.</summary>
    public string? MaSinhVien { get; set; }

    public string? TrangThaiXacMinh { get; set; }
}

public class TaoChungChiRequest
{
    [Required(ErrorMessage = "Tên chứng chỉ không được để trống.")]
    [MaxLength(60, ErrorMessage = "Tên chứng chỉ tối đa 60 ký tự.")]
    public string TenChungChi { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Ngôn ngữ tối đa 20 ký tự.")]
    public string? NgonNgu { get; set; }

    /// <summary>numeric(4,2): 0–99.99.</summary>
    public decimal? SoDiem { get; set; }

    [MaxLength(20, ErrorMessage = "Cấp độ tối đa 20 ký tự.")]
    public string? CapDo { get; set; }

    public DateOnly? NgayCap { get; set; }
    public DateOnly? NgayHetHan { get; set; }

    [MaxLength(100, ErrorMessage = "Nơi cấp tối đa 100 ký tự.")]
    public string? NoiCap { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file scan tối đa 255 ký tự.")]
    public string? UrlFileScan { get; set; }
}

public class SuaChungChiRequest : TaoChungChiRequest
{
}

/// <summary>Giáo vụ xác minh / từ chối chứng chỉ.</summary>
public class XacMinhChungChiRequest
{
    public bool Duyet { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public class ChungChiResponse
{
    public string MaChungChi { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }

    public string? TenChungChi { get; set; }
    public string? NgonNgu { get; set; }
    public decimal? SoDiem { get; set; }
    public string? CapDo { get; set; }
    public DateOnly? NgayCap { get; set; }
    public DateOnly? NgayHetHan { get; set; }
    public string? NoiCap { get; set; }
    public string? UrlFileScan { get; set; }

    /// <summary>Có file scan đính kèm thật (ảnh/PDF) hay không + tên file.</summary>
    public bool CoFileScan { get; set; }
    public string? TenFileScan { get; set; }

    public string TrangThaiXacMinh { get; set; } = string.Empty;
    public string? NguoiXacMinh { get; set; }
    public string? GhiChu { get; set; }

    public DateTime NgayTao { get; set; }
}

/// <summary>Nội dung file scan chứng chỉ để controller trả tải xuống/xem.</summary>
public class FileChungChiResult
{
    public required byte[] DuLieu { get; init; }
    public required string TenFile { get; init; }
    public required string ContentType { get; init; }
}

// ---------------------------------------------------------------------------
// P3.7b — Kỹ năng
// ---------------------------------------------------------------------------
public class KyNangQuery
{
    public string? MaSinhVien { get; set; }
}

public class TaoKyNangRequest
{
    [Required(ErrorMessage = "Danh mục kỹ năng không được để trống.")]
    public string MaDanhMucKyNang { get; set; } = string.Empty;

    /// <summary>Mức độ thành thạo 1–10.</summary>
    public short? MucDo { get; set; }

    /// <summary>numeric(3,1): 0–99.9.</summary>
    public decimal? SoNamKinhNghiem { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }
}

/// <summary>Sửa kỹ năng: không cho đổi danh mục (tránh trùng UNIQUE).</summary>
public class SuaKyNangRequest
{
    public short? MucDo { get; set; }
    public decimal? SoNamKinhNghiem { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    public string? MoTa { get; set; }
}

public class KyNangResponse
{
    public string MaKyNang { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaDanhMucKyNang { get; set; } = string.Empty;
    public string? TenKyNang { get; set; }
    public string? NhomKyNang { get; set; }
    public short? MucDo { get; set; }
    public decimal? SoNamKinhNghiem { get; set; }
    public string? MoTa { get; set; }
    public DateTime NgayTao { get; set; }
}

// ---------------------------------------------------------------------------
// P3.7c — Kinh nghiệm
// ---------------------------------------------------------------------------
public class KinhNghiemQuery
{
    public string? MaSinhVien { get; set; }
}

public class TaoKinhNghiemRequest
{
    [MaxLength(150, ErrorMessage = "Tên công ty tối đa 150 ký tự.")]
    public string? TenCongTy { get; set; }

    [MaxLength(100, ErrorMessage = "Vị trí làm việc tối đa 100 ký tự.")]
    public string? ViTriLamViec { get; set; }

    [MaxLength(100, ErrorMessage = "Lĩnh vực tối đa 100 ký tự.")]
    public string? LinhVuc { get; set; }

    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }

    [MaxLength(1000, ErrorMessage = "Mô tả công việc tối đa 1000 ký tự.")]
    public string? MoTaCongViec { get; set; }
}

public class SuaKinhNghiemRequest : TaoKinhNghiemRequest
{
}

public class KinhNghiemResponse
{
    public string MaKinhNghiem { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? TenCongTy { get; set; }
    public string? ViTriLamViec { get; set; }
    public string? LinhVuc { get; set; }
    public DateOnly? TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
    public string? MoTaCongViec { get; set; }
    public DateTime NgayTao { get; set; }
}

// ---------------------------------------------------------------------------
// P3.7d — Thông tin cơ bản sinh viên (MSSV/lớp/ngành hiển thị trên hồ sơ)
// ---------------------------------------------------------------------------
/// <summary>Thông tin cơ bản của sinh viên đang đăng nhập (để hiển thị ngành).</summary>
public class ThongTinSinhVienResponse
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string? HoTen { get; set; }
    public string? Lop { get; set; }
    public string? Khoa { get; set; }
    public string? NganhHoc { get; set; }
    public string? MaNganh { get; set; }
    public string? TenNganh { get; set; }
    public string? HeDaoTao { get; set; }
}

/// <summary>Sinh viên chọn/cập nhật ngành đào tạo của mình từ danh mục nganh (trống = xoá gắn ngành).</summary>
public class CapNhatNganhRequest
{
    public string? MaNganh { get; set; }
}
