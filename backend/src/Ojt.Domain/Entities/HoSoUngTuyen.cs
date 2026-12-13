namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng ho_so_ung_tuyen — SV ứng tuyển vào một bài tuyển dụng (P2.4 – P2.6).
/// UNIQUE (ma_sinh_vien, ma_bai): mỗi SV chỉ ứng tuyển 1 lần cho 1 job.
/// </summary>
public class HoSoUngTuyen : BaseEntity, IDeleteAuditable
{
    public string MaSinhVien { get; set; } = string.Empty;
    public string MaBai { get; set; } = string.Empty;

    /// <summary>Hồ sơ cá nhân (CV) sinh viên chọn khi nộp.</summary>
    public string? MaHoSoCaNhan { get; set; }

    /// <summary>Mentor được HR gán phụ trách sau khi lọc hồ sơ (cột ma_mentor).</summary>
    public string? MaMentor { get; set; }
    public DateTime? NgayGanMentor { get; set; }

    public string TrangThai { get; set; } = Constants.TrangThaiHoSoUngTuyen.ChoDuyet;
    public DateTime? NgayNop { get; set; }

    public DateTime? NgayPhongVan { get; set; }
    public string? HinhThucPhongVan { get; set; }
    public string? KetQuaPhongVan { get; set; }

    public string? NguoiQuyetDinh { get; set; }
    public string? LyDoTuChoi { get; set; }
    public DateTime? NgayQuyetDinh { get; set; }

    /// <summary>Thuong / RandomChotDanhSach / ThemTrucTiep (NULL với bản ghi cũ trước Đợt 2A).</summary>
    public string? NguonTiepNhan { get; set; }

    // Navigation
    public BaiTuyenDung? BaiTuyenDung { get; set; }
    public SinhVien? SinhVien { get; set; }
    public HoSoCaNhan? HoSoCaNhan { get; set; }
    public NhanVienDn? Mentor { get; set; }
}
