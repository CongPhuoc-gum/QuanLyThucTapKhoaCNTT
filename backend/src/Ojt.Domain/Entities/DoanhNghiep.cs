namespace Ojt.Domain.Entities;

/// <summary>Bảng doanh_nghiep.</summary>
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
    public DateOnly? NgayBatDauHopTac { get; set; }
    public DateOnly? NgayKetThucHopTac { get; set; }
    public string? MaGiaoVuPhuTrach { get; set; }
    public string? GhiChu { get; set; }

    /// <summary>Nguồn gốc doanh nghiệp (vd. "DeXuat" khi tạo từ đề xuất DN); các đường cũ để NULL.</summary>
    public string? NguonGoc { get; set; }
}

/// <summary>Bảng nhan_vien_dn — mentor/nhân viên doanh nghiệp, kế thừa 1-1 từ nguoi_dung.</summary>
public class NhanVienDn : BaseEntity, IDeleteAuditable
{
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? MaNguoiDung { get; set; }
    public string? ChucDanh { get; set; }
    public string? BoPhan { get; set; }
    public int? NamKinhNghiem { get; set; }
    public int? SoSinhVienHuongDanToiDa { get; set; }
    public string? TrangThaiHuongDan { get; set; }

    /// <summary>Vai trò nội bộ trong doanh nghiệp: HR / Mentor / CaHai (cột vai_tro_noi_bo).</summary>
    public string VaiTroNoiBo { get; set; } = Constants.VaiTroNoiBo.CaHai;

    public DoanhNghiep DoanhNghiep { get; set; } = null!;
    public NguoiDung? NguoiDung { get; set; }
}
