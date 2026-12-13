namespace Ojt.Domain.Entities;

/// <summary>
/// Bảng diem_thanh_phan — điểm thành phần tùy chỉnh của một bản ghi điểm tổng kết (Đợt 3A).
/// UNIQUE toàn phần (ma_diem_tong_ket, ma_thanh_phan): code dùng IgnoreQueryFilters + khôi phục bản ghi đã xoá mềm.
/// </summary>
public class DiemThanhPhan : BaseEntity, IDeleteAuditable
{
    public string MaDiemTongKet { get; set; } = string.Empty;
    public string MaThanhPhan { get; set; } = string.Empty;

    /// <summary>Người nhập điểm thành phần tùy chỉnh (nullable — điểm lõi DN/GVHD nhập qua phiếu rubric).</summary>
    public string? MaNguoiNhap { get; set; }

    /// <summary>Điểm thành phần thang 0–100 (CHECK).</summary>
    public decimal Diem { get; set; }

    public string? GhiChu { get; set; }

    public DiemTongKet? DiemTongKet { get; set; }
    public DotThanhPhanDiem? ThanhPhan { get; set; }
    public NguoiDung? NguoiNhap { get; set; }
}
