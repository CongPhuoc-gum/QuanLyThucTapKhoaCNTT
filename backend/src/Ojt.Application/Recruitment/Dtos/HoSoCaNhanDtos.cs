using System.ComponentModel.DataAnnotations;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Bộ lọc danh sách hồ sơ cá nhân (CV).</summary>
public class HoSoCaNhanQuery
{
    /// <summary>Giảng viên/giáo vụ xem CV của một sinh viên; sinh viên bỏ trống (lấy của mình).</summary>
    public string? MaSinhVien { get; set; }
}

/// <summary>Tạo/sửa hồ sơ cá nhân (CV).</summary>
public class LuuHoSoCaNhanRequest
{
    [Required(ErrorMessage = "Tiêu đề hồ sơ không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [MaxLength(150, ErrorMessage = "Vị trí mong muốn tối đa 150 ký tự.")]
    public string? ViTriMongMuon { get; set; }

    [MaxLength(2000, ErrorMessage = "Thư giới thiệu tối đa 2.000 ký tự.")]
    public string? ThuGioiThieu { get; set; }

    [MaxLength(255, ErrorMessage = "Đường dẫn file CV tối đa 255 ký tự.")]
    public string? UrlFileCv { get; set; }

    public List<string> MaKyNangs { get; set; } = new();

    public List<string> MaKinhNghiems { get; set; } = new();

    public List<string> MaChungChis { get; set; } = new();
}

/// <summary>Hồ sơ cá nhân trả về kèm kỹ năng/kinh nghiệm/chứng chỉ đã chọn.</summary>
public class HoSoCaNhanResponse
{
    public string MaHoSoCaNhan { get; set; } = string.Empty;
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? NganhHoc { get; set; }
    public string? EmailSinhVien { get; set; }

    public string TieuDe { get; set; } = string.Empty;
    public string? ViTriMongMuon { get; set; }
    public string? ThuGioiThieu { get; set; }
    public string? UrlFileCv { get; set; }

    public List<KyNangResponse> KyNangs { get; set; } = new();
    public List<KinhNghiemResponse> KinhNghiems { get; set; } = new();
    public List<ChungChiResponse> ChungChis { get; set; } = new();

    public DateTime NgayTao { get; set; }
    public DateTime? NgaySua { get; set; }
}

/// <summary>Giảng viên/giáo vụ thêm hồ sơ sinh viên vào bài tuyển dụng.</summary>
public class ThemSinhVienVaoBaiRequest
{
    [Required(ErrorMessage = "Bài tuyển dụng không được để trống.")]
    public string MaBai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Sinh viên không được để trống.")]
    public string MaSinhVien { get; set; } = string.Empty;

    /// <summary>Hồ sơ (CV) của sinh viên — bỏ trống thì lấy hồ sơ mới nhất.</summary>
    public string? MaHoSoCaNhan { get; set; }
}

/// <summary>Kết quả tìm sinh viên để thêm vào bài tuyển dụng.</summary>
public class SinhVienChonResponse
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaSoSinhVien { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Lop { get; set; }
    public string? NganhHoc { get; set; }
    public int SoHoSoCaNhan { get; set; }
}
