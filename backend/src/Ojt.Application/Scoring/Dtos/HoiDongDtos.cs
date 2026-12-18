using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Scoring.Dtos;

/// <summary>Tạo hội đồng chấm điểm cho một đợt (Trưởng bộ môn/Admin chọn số thành viên).</summary>
public class TaoHoiDongRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên hội đồng không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên hội đồng tối đa 150 ký tự.")]
    public string TenHoiDong { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Phòng tối đa 100 ký tự.")]
    public string? Phong { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }

    public List<string> MaCacGiangVien { get; set; } = new();
}

/// <summary>Tạo nhiều hội đồng trong một đợt (wizard "Chia hội đồng") — validate toàn bộ trước khi tạo bất kỳ bản ghi nào.</summary>
public class TaoHangLoatHoiDongRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    public List<HangMucTaoHoiDong> CacHoiDong { get; set; } = new();
}

/// <summary>Một hội đồng trong yêu cầu tạo hàng loạt (sinh viên có thể trống — tạo trước, gán sau).</summary>
public class HangMucTaoHoiDong
{
    [Required(ErrorMessage = "Tên hội đồng không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên hội đồng tối đa 150 ký tự.")]
    public string TenHoiDong { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Phòng tối đa 100 ký tự.")]
    public string? Phong { get; set; }

    public List<string> MaCacGiangVien { get; set; } = new();
    public List<string> MaCacSinhVien { get; set; } = new();
}

/// <summary>Sửa hội đồng + đồng bộ danh sách giảng viên thành viên.</summary>
public class SuaHoiDongRequest
{
    [Required(ErrorMessage = "Tên hội đồng không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên hội đồng tối đa 150 ký tự.")]
    public string TenHoiDong { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Phòng tối đa 100 ký tự.")]
    public string? Phong { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }

    public List<string> MaCacGiangVien { get; set; } = new();
}

/// <summary>Một giảng viên trong ô chọn thành viên hội đồng (chỉ tài khoản đang hoạt động).</summary>
public class GiangVienChonResponse
{
    /// <summary>Mã hồ sơ giảng viên (FK giang_vien) — đúng loại mã maCacGiangVien của POST /hoi-dong.</summary>
    public string MaGiangVien { get; set; } = string.Empty;
    public string MaNguoiDung { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

/// <summary>Gán danh sách sinh viên vào hội đồng.</summary>
public class GanSinhVienHoiDongRequest
{
    public List<string> MaCacSinhVien { get; set; } = new();
}

public class HoiDongThanhVienResponse
{
    public string MaGiangVien { get; set; } = string.Empty;
    public string? MaSoGiangVien { get; set; }
    public string? HoTen { get; set; }
}

public class HoiDongSinhVienResponse
{
    public string MaSinhVien { get; set; } = string.Empty;

    /// <summary>Bản ghi điểm tổng kết của SV trong đợt (null nếu chưa chốt) — để GV nhập điểm hội đồng.</summary>
    public string? MaDiem { get; set; }
    public string? MaSoSinhVien { get; set; }
    public string? HoTen { get; set; }

    /// <summary>GV đang xem đã nhập điểm hội đồng cho SV này hay chưa (chỉ có ý nghĩa với GV thành viên).</summary>
    public bool? DaNhapCuaToi { get; set; }

    /// <summary>Điểm trung bình hội đồng quy 100 — chỉ khi MỌI thành viên đã nhập.</summary>
    public decimal? DiemTrungBinh100 { get; set; }
}

public class HoiDongResponse
{
    public string MaHoiDong { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string TenHoiDong { get; set; } = string.Empty;
    public string? Phong { get; set; }
    public string? GhiChu { get; set; }
    public List<HoiDongThanhVienResponse> DanhSachThanhVien { get; set; } = new();
    public List<HoiDongSinhVienResponse> DanhSachSinhVien { get; set; } = new();
    public int TongThanhVien { get; set; }
    public int TongSinhVien { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>GV thành viên nhập điểm hội đồng thang 0–10 cho một bản ghi điểm.</summary>
public class NhapDiemHoiDongRequest
{
    public decimal Diem { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

/// <summary>Một dòng điểm hội đồng của từng GV (chỉ trả cho vai trò điều phối).</summary>
public class DiemHoiDongChiTietItem
{
    public string MaGiangVien { get; set; } = string.Empty;
    public string? HoTenGiangVien { get; set; }
    public decimal Diem { get; set; }
}

/// <summary>
/// Trạng thái nhập điểm hội đồng của một bản ghi điểm — BLIND: trước khi đủ mọi thành viên
/// nhập thì không trả điểm của người khác (chỉ đếm số đã nhập); vai trò điều phối thấy chi tiết.
/// </summary>
public class DiemHoiDongTrangThaiResponse
{
    public decimal? DiemCuaToi { get; set; }
    public int SoDaNhap { get; set; }
    public int TongThanhVien { get; set; }
    public bool DaDu { get; set; }
    public decimal? TrungBinh100 { get; set; }
    public List<DiemHoiDongChiTietItem>? DanhSachChiTiet { get; set; }
}

/// <summary>Thống kê điểm của một đợt (chỉ đếm bản ghi ĐÃ KHÓA cho phân bố/trung bình).</summary>
public class ThongKeDiemResponse
{
    public string MaDot { get; set; } = string.Empty;
    public int TongSoBanGhi { get; set; }
    public int DaKhoa { get; set; }
    public int ChuaKhoa { get; set; }
    public int ChuaDuDiem { get; set; }
    public decimal? DiemTrungBinhCuaDaKhoa { get; set; }
    public decimal? DiemThapNhat { get; set; }
    public decimal? DiemCaoNhat { get; set; }
    public Dictionary<string, int> PhanBoXepLoai { get; set; } = new();
}
