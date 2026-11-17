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

/// <summary>Trạng thái đợt thực tập (CHECK constraint bảng dot_ojt).</summary>
public static class TrangThaiDotOjt
{
    public const string ChuanBi = "ChuanBi";
    public const string DangDienRa = "DangDienRa";
    public const string DaKetThuc = "DaKetThuc";
    public const string DaKhoa = "DaKhoa";

    public static readonly string[] TatCa = { ChuanBi, DangDienRa, DaKetThuc, DaKhoa };
}

/// <summary>Trạng thái duyệt bài tuyển dụng (CHECK constraint bảng bai_tuyen_dung).</summary>
public static class TrangThaiDuyetBaiTuyenDung
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string TraVe = "TraVe";
}

/// <summary>Trạng thái tuyển của bài tuyển dụng (CHECK constraint bảng bai_tuyen_dung).</summary>
public static class TrangThaiTuyen
{
    public const string DangTuyen = "DangTuyen";
    public const string DaDong = "DaDong";
    public const string DaKhoa = "DaKhoa";
}

/// <summary>Trạng thái hồ sơ ứng tuyển (CHECK constraint bảng ho_so_ung_tuyen).</summary>
public static class TrangThaiHoSoUngTuyen
{
    public const string ChoDuyet = "ChoDuyet";
    public const string MoiPV = "MoiPV";
    public const string TiepNhan = "TiepNhan";
    public const string TuChoi = "TuChoi";
}

/// <summary>Hình thức phỏng vấn (P2.6 — MVP chỉ hỗ trợ online).</summary>
public static class HinhThucPhongVan
{
    public const string Online = "ONLINE";
    public const string TrucTiep = "TRUC_TIEP";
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
    public const string DotOjt = "dot_ojt";
    public const string BaiTuyenDung = "bai_tuyen_dung";
    public const string HoSoUngTuyen = "ho_so_ung_tuyen";
}
