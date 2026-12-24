using System.ComponentModel.DataAnnotations;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Bộ lọc danh sách hồ sơ ứng tuyển.</summary>
public class HoSoUngTuyenQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaBai { get; set; }
    public string? MaDot { get; set; }
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
}

/// <summary>Sinh viên nộp hồ sơ ứng tuyển vào một bài tuyển dụng.</summary>
public class NopHoSoRequest
{
    [Required(ErrorMessage = "Bài tuyển dụng không được để trống.")]
    public string MaBai { get; set; } = string.Empty;

    /// <summary>Hồ sơ cá nhân (CV) sinh viên chọn để nộp.</summary>
    [Required(ErrorMessage = "Hồ sơ ứng tuyển không được để trống.")]
    public string MaHoSoCaNhan { get; set; } = string.Empty;
}

/// <summary>Doanh nghiệp mời sinh viên phỏng vấn online (P2.6).</summary>
public class MoiPhongVanRequest
{
    public DateTime NgayPhongVan { get; set; }

    /// <summary>MVP chỉ hỗ trợ ONLINE.</summary>
    public string HinhThuc { get; set; } = HinhThucPhongVan.Online;

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Doanh nghiệp nhập kết quả phỏng vấn: tiếp nhận (trừ slot) hoặc từ chối.</summary>
public class KetQuaPhongVanRequest
{
    public bool TiepNhan { get; set; }

    [MaxLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string? LyDoTuChoi { get; set; }

    [MaxLength(500, ErrorMessage = "Kết quả phỏng vấn tối đa 500 ký tự.")]
    public string? KetQuaPhongVan { get; set; }

    /// <summary>Mentor phụ trách (bắt buộc khi doanh nghiệp đã có mentor).</summary>
    public string? MaMentor { get; set; }
}

/// <summary>HR gán mentor phụ trách cho hồ sơ ứng tuyển.</summary>
public class GanMentorRequest
{
    [Required(ErrorMessage = "Mentor không được để trống.")]
    public string MaMentor { get; set; } = string.Empty;
}

/// <summary>Nhân viên doanh nghiệp (dùng cho danh sách mentor khi gán).</summary>
public class NhanVienDnResponse
{
    public string MaNhanVien { get; set; } = string.Empty;
    public string? HoTen { get; set; }
    public string? Email { get; set; }
    public string? ChucDanh { get; set; }
    public string? BoPhan { get; set; }
    public string VaiTroNoiBo { get; set; } = string.Empty;
    public int? SoSinhVienHuongDanToiDa { get; set; }
}

public class HoSoUngTuyenResponse
{
    public string MaHoSo { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;
    public string? TenViTri { get; set; }
    public string? TenDoanhNghiep { get; set; }
    public string? MaDot { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public string? MaSoSinhVien { get; set; }
    public string? HoTenSinhVien { get; set; }
    public string? EmailSinhVien { get; set; }
    public string? Lop { get; set; }
    public string? NganhHoc { get; set; }

    /// <summary>Hồ sơ (CV) đã dùng khi nộp — có thể null với dữ liệu cũ.</summary>
    public string? MaHoSoCaNhan { get; set; }
    public string? TieuDeHoSo { get; set; }
    public string? ViTriMongMuon { get; set; }

    /// <summary>Link CV bên ngoài (dữ liệu cũ).</summary>
    public string? UrlFileCv { get; set; }

    /// <summary>Link hồ sơ năng lực số sinh viên đã gắn trong CV dùng khi nộp (nếu có).</summary>
    public string? UrlHoSoNangLucSo { get; set; }

    /// <summary>Hồ sơ có file PDF đính kèm hay không.</summary>
    public bool CoFileCv { get; set; }

    public string? TenFileCv { get; set; }

    /// <summary>Mentor được HR gán phụ trách.</summary>
    public string? MaMentor { get; set; }
    public string? TenMentor { get; set; }
    public string? EmailMentor { get; set; }
    public DateTime? NgayGanMentor { get; set; }

    public string TrangThai { get; set; } = string.Empty;
    public string? NguonTiepNhan { get; set; }
    public DateTime? NgayNop { get; set; }
    public DateTime? NgayPhongVan { get; set; }
    public string? HinhThucPhongVan { get; set; }
    public string? KetQuaPhongVan { get; set; }
    public string? LyDoTuChoi { get; set; }
    public DateTime? NgayQuyetDinh { get; set; }

    /// <summary>Có gửi được email thông báo cho SV hay chưa (MVP: chưa cấu hình SMTP).</summary>
    public bool DaGuiEmail { get; set; }

    public DateTime NgayTao { get; set; }
}

/// <summary>Kết quả trừ slot tuyển dụng, kèm thông tin còn lại để UI hiển thị.</summary>
public class KetQuaTiepNhanResponse
{
    public string MaHoSo { get; set; } = string.Empty;
    public string TrangThai { get; set; } = string.Empty;
    public int SoLuongConLai { get; set; }
    public int PhienBan { get; set; }
    public bool DaGuiEmail { get; set; }
}
