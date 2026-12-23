using System.ComponentModel.DataAnnotations;

namespace Ojt.Application.Recruitment.Dtos;

/// <summary>Bộ lọc danh sách bài tuyển dụng.</summary>
public class BaiTuyenDungQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? MaDot { get; set; }
    public string? MaDoanhNghiep { get; set; }
    public string? MaNganh { get; set; }
    public string? TrangThaiDuyet { get; set; }
    public string? TrangThaiTuyen { get; set; }
    public string? TuKhoa { get; set; }
}

public class YeuCauKyNangRequest
{
    [Required(ErrorMessage = "Mã danh mục kỹ năng không được để trống.")]
    public string MaDanhMucKyNang { get; set; } = string.Empty;

    /// <summary>Mức độ tối thiểu 1–5.</summary>
    public short? MucDoToiThieu { get; set; }

    public bool BatBuoc { get; set; }
}

public class YeuCauNgoaiNguRequest
{
    [Required(ErrorMessage = "Ngôn ngữ không được để trống.")]
    [MaxLength(20, ErrorMessage = "Ngôn ngữ tối đa 20 ký tự.")]
    public string NgonNgu { get; set; } = string.Empty;

    /// <summary>Điểm ngoại ngữ tối thiểu (0–100).</summary>
    public decimal? DiemToiThieu { get; set; }

    [MaxLength(20, ErrorMessage = "Cấp độ tối đa 20 ký tự.")]
    public string? CapDoToiThieu { get; set; }

    public bool BatBuoc { get; set; }
}

public class TaoBaiTuyenDungRequest
{
    [Required(ErrorMessage = "Đợt thực tập không được để trống.")]
    public string MaDot { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên vị trí không được để trống.")]
    [MaxLength(150, ErrorMessage = "Tên vị trí tối đa 150 ký tự.")]
    public string TenViTri { get; set; } = string.Empty;

    /// <summary>Ngành tuyển dụng (tùy chọn; trống = tuyển mọi ngành của trường).</summary>
    public string? MaNganh { get; set; }

    [MaxLength(1000, ErrorMessage = "Mô tả công việc tối đa 1000 ký tự.")]
    public string? MoTaCongViec { get; set; }

    [MaxLength(1000, ErrorMessage = "Yêu cầu chung tối đa 1000 ký tự.")]
    public string? YeuCauChung { get; set; }

    public int SoLuong { get; set; }

    /// <summary>FALSE = không phỏng vấn, tuyển thẳng theo chỉ tiêu (mặc định TRUE như tin cũ).</summary>
    public bool CanPhongVan { get; set; } = true;

    public DateOnly? HanNopUngTuyen { get; set; }

    [MaxLength(150, ErrorMessage = "Địa điểm tối đa 150 ký tự.")]
    public string? DiaDiem { get; set; }

    [MaxLength(20, ErrorMessage = "Loại hình làm việc tối đa 20 ký tự.")]
    public string? LoaiHinhLamViec { get; set; }

    [MaxLength(100, ErrorMessage = "Mức hỗ trợ tối đa 100 ký tự.")]
    public string? MucHoTro { get; set; }

    public short? SoNamKinhNghiemToiThieu { get; set; }

    [MaxLength(500, ErrorMessage = "Mô tả kinh nghiệm tối đa 500 ký tự.")]
    public string? MoTaKinhNghiem { get; set; }

    public List<YeuCauKyNangRequest> YeuCauKyNangs { get; set; } = new();
    public List<YeuCauNgoaiNguRequest> YeuCauNgoaiNgus { get; set; } = new();
}

public class SuaBaiTuyenDungRequest : TaoBaiTuyenDungRequest
{
}

public class TraVeBaiTuyenDungRequest
{
    [Required(ErrorMessage = "Lý do trả về không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do trả về tối đa 500 ký tự.")]
    public string LyDo { get; set; } = string.Empty;
}

public class BaiTuyenDungResponse
{
    public string MaBai { get; set; } = string.Empty;
    public string MaDot { get; set; } = string.Empty;
    public string? TenDot { get; set; }
    public string MaDoanhNghiep { get; set; } = string.Empty;
    public string? TenDoanhNghiep { get; set; }

    /// <summary>HR đăng bài tuyển dụng.</summary>
    public string? MaHrPhuTrach { get; set; }
    public string? TenHrPhuTrach { get; set; }

    /// <summary>Ngành tuyển dụng (null = mọi ngành).</summary>
    public string? MaNganh { get; set; }
    public string? TenNganh { get; set; }

    public string TenViTri { get; set; } = string.Empty;
    public string? MoTaCongViec { get; set; }
    public string? YeuCauChung { get; set; }
    public int SoLuong { get; set; }
    public int SoLuongConLai { get; set; }
    public int PhienBan { get; set; }
    public DateOnly? HanNopUngTuyen { get; set; }

    /// <summary>Hạn ứng tuyển chung của đợt — sinh viên chỉ được ứng tuyển trong 1 tháng đầu đợt.</summary>
    public DateOnly? HanUngTuyenDot { get; set; }
    public string? DiaDiem { get; set; }
    public string? LoaiHinhLamViec { get; set; }
    public string? MucHoTro { get; set; }
    public short? SoNamKinhNghiemToiThieu { get; set; }
    public string? MoTaKinhNghiem { get; set; }
    public string TrangThaiDuyet { get; set; } = string.Empty;
    public string? NguoiDuyet { get; set; }
    public string? TenNguoiDuyet { get; set; }
    public DateTime? NgayDuyet { get; set; }
    public string? LyDoTraVe { get; set; }
    public string TrangThaiTuyen { get; set; } = string.Empty;
    public bool CanPhongVan { get; set; } = true;
    public int SoHoSoUngTuyen { get; set; }
    public List<YeuCauKyNangResponse> YeuCauKyNangs { get; set; } = new();
    public List<YeuCauNgoaiNguResponse> YeuCauNgoaiNgus { get; set; } = new();
    public DateTime NgayTao { get; set; }
}

public class YeuCauKyNangResponse
{
    public string MaDanhMucKyNang { get; set; } = string.Empty;
    public string? TenKyNang { get; set; }
    public short? MucDoToiThieu { get; set; }
    public bool BatBuoc { get; set; }
}

public class YeuCauNgoaiNguResponse
{
    public string NgonNgu { get; set; } = string.Empty;
    public decimal? DiemToiThieu { get; set; }
    public string? CapDoToiThieu { get; set; }
    public bool BatBuoc { get; set; }
}

public class DanhMucKyNangResponse
{
    public string MaDanhMucKyNang { get; set; } = string.Empty;
    public string TenKyNang { get; set; } = string.Empty;
    public string? NhomKyNang { get; set; }
    public string? MoTa { get; set; }
}
