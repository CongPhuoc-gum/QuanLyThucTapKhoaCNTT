namespace Ojt.Domain.Entities;

/// <summary>Bảng nguoi_dung — tài khoản đăng nhập của TẤT CẢ vai trò.</summary>
public class NguoiDung : BaseEntity, IDeleteAuditable
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;

    /// <summary>
    /// Vai trò phụ (kiêm nhiệm), cách nhau bởi dấu phẩy — ví dụ giảng viên kiêm
    /// Trưởng bộ môn. Chỉ dùng để mở thêm quyền đọc; vai trò chính vẫn quyết định
    /// hồ sơ và phạm vi ghi dữ liệu.
    /// </summary>
    public string? VaiTroPhu { get; set; }

    public string? MatKhauHash { get; set; }
    public bool PhaiDoiMatKhau { get; set; } = true;

    public string? GioiTinh { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? Cccd { get; set; }
    public DateOnly? CccdNgayCap { get; set; }
    public string? CccdNoiCap { get; set; }
    public string? SoDienThoai { get; set; }
    public string? AnhDaiDien { get; set; }
    public string? DiaChiThuongTru { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiNguoiDung.HoatDong;

    // Truy vết cấp tài khoản / khóa tài khoản (FK khai báo trong DB, không cần navigation)
    public string? MaGiaoVuCap { get; set; }
    public DateOnly? NgayCapTaiKhoan { get; set; }
    public string? MaNguoiKhoa { get; set; }
    public DateTime? NgayKhoa { get; set; }
    public string? LyDoKhoa { get; set; }

    // Hồ sơ kế thừa 1-1
    public SinhVien? SinhVien { get; set; }
    public GiangVien? GiangVien { get; set; }
    public GiaoVu? GiaoVu { get; set; }
    public NhanVienDn? NhanVienDn { get; set; }
}
