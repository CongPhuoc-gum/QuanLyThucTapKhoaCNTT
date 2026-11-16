namespace Ojt.Domain.Entities;

public class NguoiDung : BaseEntity, IDeleteAuditable
{
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty;
    public string? MatKhauHash { get; set; }
    public bool PhaiDoiMatKhau { get; set; } = true;
    public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? Cccd { get; set; }
    public DateTime? CccdNgayCap { get; set; }
    public string? CccdNoiCap { get; set; }
    public string? SoDienThoai { get; set; }
    public string? AnhDaiDien { get; set; }
    public string? DiaChiThuongTru { get; set; }
    public string TrangThai { get; set; } = "HoatDong";
    public string? MaGiaoVuCap { get; set; }
    public DateTime? NgayCapTaiKhoan { get; set; }
    public string? MaNguoiKhoa { get; set; }
    public DateTime? NgayKhoa { get; set; }
    public string? LyDoKhoa { get; set; }

    // Navigation properties
    public virtual NguoiDung? NguoiKhoa { get; set; }
    public virtual NguoiDung? GiaoVuCap { get; set; }
    public virtual SinhVien? SinhVien { get; set; }
    public virtual GiangVien? GiangVien { get; set; }
    public virtual GiaoVu? GiaoVu { get; set; }
    public virtual DoanhNghiep? DoanhNghiepNhanVien { get; set; }
}
