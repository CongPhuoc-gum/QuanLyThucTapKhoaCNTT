namespace Ojt.Application.Companies.Dtos;

/// <summary>Danh sách DN cho màn hình gửi thư / cấp tài khoản hàng loạt (chỉ lãnh đạo & TBM/Admin).</summary>
public class DoanhNghiepDeGuiMailResponse
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? MaSoThue { get; set; }
    public string? TrangThai { get; set; }
    public string? EmailLienHe { get; set; }
    public bool CoDeXuatHrMentor { get; set; }
    public int SoTaiKhoanDangNhap { get; set; }
    public int SoPhienDaNhan { get; set; }
}

/// <summary>Thông tin rút gọn của doanh nghiệp để đổ vào ô chọn (tạo phiên, import Excel).</summary>
public class DoanhNghiepLookupResponse
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string? MaSoThue { get; set; }
    public string? DiaChiTruSo { get; set; }
    public string? LoaiDoanhNghiep { get; set; }
    public string? TrangThai { get; set; }

    /// <summary>Điểm uy tín DN = TB feedback của SV (làm tròn 2), null khi chưa có feedback.</summary>
    public decimal? DiemUyTin { get; set; }

    /// <summary>Số lượt feedback đã nhận.</summary>
    public int SoFeedback { get; set; }

    /// <summary>Số phiên thực tập của DN (không tính bản ghi đã xoá mềm).</summary>
    public int SoPhienDaNhan { get; set; }

    /// <summary>Số bài tuyển dụng của DN (không tính bản ghi đã xoá mềm).</summary>
    public int SoBaiTuyenDung { get; set; }

    /// <summary>Tên đợt của hoạt động gần nhất (phiên hoặc bài tuyển dụng mới nhất); null nếu DN chưa có hoạt động.</summary>
    public string? KyHoatDongGanNhat { get; set; }

    /// <summary>
    /// Số nhân viên DN đăng nhập được (có nguoi_dung liên kết + mật khẩu hash);
    /// hồ sơ mentor chưa đăng nhập (chưa có mật khẩu) KHÔNG tính.
    /// </summary>
    public int SoTaiKhoanDangNhap { get; set; }
}
