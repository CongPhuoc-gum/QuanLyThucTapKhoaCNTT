namespace Ojt.Domain.Entities;

/// <summary>Bảng bai_tuyen_dung — doanh nghiệp đăng bài tuyển thực tập (P2.2).</summary>
public class BaiTuyenDung : BaseEntity, IDeleteAuditable
{
    public string MaDot { get; set; } = string.Empty;
    public string MaDoanhNghiep { get; set; } = string.Empty;

    /// <summary>Nhân viên HR đăng bài (cột ma_hr_phu_trach).</summary>
    public string? MaHrPhuTrach { get; set; }

    /// <summary>Ngành tuyển dụng theo danh mục; trống = tuyển mọi ngành.</summary>
    public string? MaNganh { get; set; }

    public string TenViTri { get; set; } = string.Empty;
    public string? MoTaCongViec { get; set; }
    public string? YeuCauChung { get; set; }

    public int SoLuong { get; set; }

    /// <summary>Số slot còn lại; trừ dần trong transaction khi DN tiếp nhận SV (P2.5).</summary>
    public int SoLuongConLai { get; set; }

    /// <summary>Tăng mỗi lần trừ slot — dùng để phát hiện cập nhật đồng thời.</summary>
    public int PhienBan { get; set; }

    public DateOnly? HanNopUngTuyen { get; set; }
    public string? DiaDiem { get; set; }
    public string? LoaiHinhLamViec { get; set; }
    public string? MucHoTro { get; set; }
    public short? SoNamKinhNghiemToiThieu { get; set; }
    public string? MoTaKinhNghiem { get; set; }

    public string TrangThaiDuyet { get; set; } = Constants.TrangThaiDuyetBaiTuyenDung.ChoDuyet;
    public string? NguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTraVe { get; set; }

    public string TrangThaiTuyen { get; set; } = Constants.TrangThaiTuyen.DangTuyen;

    /// <summary>TRUE = tin có phỏng vấn (mặc định tin cũ); FALSE = tuyển thẳng theo chỉ tiêu (random Đợt 2B dùng cờ này).</summary>
    public bool CanPhongVan { get; set; } = true;

    // Navigation
    public DoanhNghiep? DoanhNghiep { get; set; }
    public DotOjt? DotOjt { get; set; }
    public NhanVienDn? HrPhuTrach { get; set; }
    public Nganh? Nganh { get; set; }
    public List<YeuCauKyNang> YeuCauKyNangs { get; set; } = new();
    public List<YeuCauNgoaiNgu> YeuCauNgoaiNgus { get; set; } = new();
}
