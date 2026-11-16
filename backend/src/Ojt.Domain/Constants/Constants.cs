namespace Ojt.Domain.Constants;

/// <summary>8 vai trò trong hệ thống (đúng CHECK constraint của bảng nguoi_dung).</summary>
public static class VaiTro
{
    public const string SinhVien = "SinhVien";
    public const string GiangVien = "GiangVien";
    public const string GiaoVu = "GiaoVu";
    public const string NhanVienDN = "NhanVienDN";
    public const string Admin = "Admin";
    public const string LanhDaoKhoa = "LanhDaoKhoa";
    public const string TrungKhoa = "TrungKhoa";
    public const string TrungBoMon = "TrungBoMon";

    public static readonly string[] TatCa =
    {
        SinhVien, GiangVien, GiaoVu, NhanVienDN, Admin, LanhDaoKhoa, TrungKhoa, TrungBoMon
    };

    /// <summary>Các vai trò được quản lý tài khoản người dùng.</summary>
    public static bool DuocQuanLyTaiKhoan(string vaiTro)
        => vaiTro is Admin or GiaoVu;
}

/// <summary>Trạng thái tài khoản (CHECK constraint bảng nguoi_dung).</summary>
public static class TrangThaiNguoiDung
{
    public const string HoatDong = "HoatDong";
    public const string TamKhoa = "TamKhoa";
    public const string DaKhoa = "DaKhoa";
}

/// <summary>Hành động ghi nhật ký hệ thống (CHECK constraint bảng nhat_ky_he_thong).</summary>
public static class HanhDong
{
    public const string Them = "THEM";
    public const string Sua = "SUA";
    public const string Xoa = "XOA";
    public const string GhiDe = "GHI_DE";
    public const string MoHan = "MO_HAN";
    public const string KhoaDiem = "KHOA_DIEM";
}

/// <summary>Tên bảng dùng trong nhật ký hệ thống.</summary>
public static class TenBang
{
    public const string NguoiDung = "nguoi_dung";
    public const string SinhVien = "sinh_vien";
    public const string GiangVien = "giang_vien";
    public const string GiaoVu = "giao_vu";
    public const string DoanhNghiep = "doanh_nghiep";
    public const string NhanVienDn = "nhan_vien_dn";
}
