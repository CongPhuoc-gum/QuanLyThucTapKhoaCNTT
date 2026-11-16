namespace Ojt.Domain.Entities;

public class DoanhNghiep : BaseEntity, IDeleteAuditable
{
    public string TenDoanhNghiep { get; set; } = string.Empty;
    public string MaSoThue { get; set; } = string.Empty;
    public string? LinhVuc { get; set; }
    public string? Website { get; set; }
    public string? EmailLienHe { get; set; }
    public string? SoDienThoaiLienHe { get; set; }
    public string? DiaChiTruSo { get; set; }
    public string? DiaChiChiNhanhThucTap { get; set; }
    public string? TinhThanh { get; set; }
    public string? AnhLogo { get; set; }
    public string? GioiThieu { get; set; }
    public string? LoaiDoanhNghiep { get; set; }
    public string TrangThai { get; set; } = "ChoPhepTaoTaiKhoan";
    public DateTime? NgayBatDauHopTac { get; set; }
    public DateTime? NgayKetThucHopTac { get; set; }
    public string? MaGiaoVuPhuTrach { get; set; }
    public string? GhiChu { get; set; }

    public virtual GiaoVu? GiaoVuPhuTrach { get; set; }
    public virtual NhanVienDn? NhanVien { get; set; }
}
