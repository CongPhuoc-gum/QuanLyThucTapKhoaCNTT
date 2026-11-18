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

    /// <summary>Giáo vụ / Admin: được ghi (tạo – sửa – duyệt) dữ liệu đào tạo.</summary>
    public static bool LaQuanLyDaoTao(string? vaiTro)
        => vaiTro is Admin or GiaoVu;

    /// <summary>Vai trò được xem toàn bộ dữ liệu thực tập (không phải dữ liệu của riêng mình).</summary>
    public static bool DuocXemToanBo(string? vaiTro)
        => vaiTro is Admin or GiaoVu or LanhDaoKhoa or TrungKhoa or TrungBoMon;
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

/// <summary>Trạng thái phiên thực tập (CHECK constraint bảng phien_ojt).</summary>
public static class TrangThaiPhienOjt
{
    public const string DangThucTap = "DangThucTap";
    public const string DaHoanThanh = "DaHoanThanh";
    public const string Rut = "Rut";
    public const string BaoLuu = "BaoLuu";
    public const string Ngung = "Ngung";

    public static readonly string[] TatCa = { DangThucTap, DaHoanThanh, Rut, BaoLuu, Ngung };

    /// <summary>
    /// Luồng trạng thái hợp lệ: đang thực tập ↔ bảo lưu/ngừng, và đang thực tập → hoàn thành/rút.
    /// </summary>
    public static bool ChuyenDuoc(string tu, string den)
        => tu switch
        {
            DangThucTap => den is DaHoanThanh or Rut or BaoLuu or Ngung,
            BaoLuu or Ngung => den == DangThucTap,
            _ => false
        };
}

/// <summary>Trạng thái duyệt nhật ký tuần (CHECK constraint bảng nhat_ky_tuan).</summary>
public static class TrangThaiDuyetNhatKy
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string KhongDuyet = "KhongDuyet";
    public const string GhiDe = "GhiDe";

    public static readonly string[] TatCa = { ChoDuyet, DaDuyet, KhongDuyet, GhiDe };
}

/// <summary>Loại lịch nộp báo cáo (CHECK constraint bảng lich_bao_cao).</summary>
public static class LoaiLichBaoCao
{
    public const string DeCuong = "DeCuong";
    public const string NhatKy = "NhatKy";
    public const string BieuMauKy = "BieuMauKy";
    public const string BaoCao = "BaoCao";

    public static readonly string[] TatCa = { DeCuong, NhatKy, BieuMauKy, BaoCao };
}

/// <summary>Trạng thái nộp bài so với hạn (CHECK constraint bảng bai_nop).</summary>
public static class TrangThaiNopBai
{
    public const string DungHan = "DungHan";
    public const string Muon = "Muon";
    public const string Khoa = "Khoa";
}

/// <summary>Trạng thái duyệt bài nộp (CHECK constraint bảng bai_nop).</summary>
public static class TrangThaiDuyetBaiNop
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string KhongDuyet = "KhongDuyet";
}

/// <summary>Trạng thái duyệt tờ trình doanh nghiệp ngoài (CHECK constraint bảng to_trinh_doanh_nghiep_ngoai).</summary>
public static class TrangThaiDuyetToTrinh
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string TuChoi = "TuChoi";
}

/// <summary>
/// Trạng thái xác minh chứng chỉ ngoại ngữ (cột không có CHECK constraint nên dùng hằng số nội bộ).
/// </summary>
public static class TrangThaiXacMinhChungChi
{
    public const string ChoXacMinh = "ChoXacMinh";
    public const string DaXacMinh = "DaXacMinh";
    public const string TuChoi = "TuChoi";

    public static readonly string[] TatCa = { ChoXacMinh, DaXacMinh, TuChoi };
}

/// <summary>Trạng thái doanh nghiệp (CHECK constraint bảng doanh_nghiep).</summary>
public static class TrangThaiDoanhNghiep
{
    public const string ChoPhepTaoTaiKhoan = "ChoPhepTaoTaiKhoan";
    public const string DangHopTac = "DangHopTac";
    public const string DungHopTac = "DungHopTac";
    public const string NgungHopTac = "NgungHopTac";
}

/// <summary>Loại doanh nghiệp (CHECK constraint bảng doanh_nghiep).</summary>
public static class LoaiDoanhNghiep
{
    public const string LienKet = "LienKet";
    public const string NgoaiLienKet = "NgoaiLienKet";
}

/// <summary>
/// Giới hạn nghiệp vụ P3 (ghi rõ để tránh hard-code rải rác trong service).
/// </summary>
public static class GioiHanP3
{
    /// <summary>Một giảng viên hướng dẫn tối đa 15 sinh viên / đợt (P3.1).</summary>
    public const int SoSinhVienToiDaCuaGiangVien = 15;

    /// <summary>Nhật ký tuần chỉ nhận tuần 1–20 (CHECK constraint bảng nhat_ky_tuan).</summary>
    public const int TuanNhoNhat = 1;
    public const int TuanLonNhat = 20;

    /// <summary>Sau 7 ngày mentor chưa duyệt thì GVHD được duyệt thay (P3.3).</summary>
    public const int SoNgayChoMentorDuyet = 7;

    /// <summary>Điểm đánh giá nhật ký dùng thang 1–10.</summary>
    public const int DiemDanhGiaNhoNhat = 1;
    public const int DiemDanhGiaLonNhat = 10;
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

    // P3 — phiên thực tập, nhật ký, bài nộp, DN ngoài, hồ sơ SV
    public const string PhienOjt = "phien_ojt";
    public const string NhatKyTuan = "nhat_ky_tuan";
    public const string LichBaoCao = "lich_bao_cao";
    public const string BaiNop = "bai_nop";
    public const string ToTrinhDoanhNghiepNgoai = "to_trinh_doanh_nghiep_ngoai";
    public const string ChungChiNgoaiNgu = "chung_chi_ngoai_ngu";
    public const string KyNang = "ky_nang";
    public const string KinhNghiem = "kinh_nghiem";
}
