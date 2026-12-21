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

    /// <summary>Vai trò lãnh đạo (chỉ đọc dữ liệu toàn khoa/bộ môn).</summary>
    public static bool LaLanhDao(string? vaiTro)
        => vaiTro is LanhDaoKhoa or TrungKhoa or TrungBoMon;

    /// <summary>Vai trò được xem toàn bộ dữ liệu thực tập (không phải dữ liệu của riêng mình).</summary>
    public static bool DuocXemToanBo(string? vaiTro)
        => vaiTro is Admin or GiaoVu or LanhDaoKhoa or TrungKhoa or TrungBoMon;

    /// <summary>
    /// Xem toàn bộ khi vai trò chính hoặc bất kỳ vai trò phụ nào đủ quyền.
    /// Giảng viên kiêm Trưởng bộ môn dùng quyền đọc của vai trò phụ, nhưng vẫn
    /// giữ phạm vi ghi theo vai trò chính (chỉ chấm/duyệt phiên mình phụ trách).
    /// </summary>
    public static bool DuocXemToanBo(IEnumerable<string> vaiTros)
        => vaiTros.Any(v => DuocXemToanBo(v));

    /// <summary>Tách chuỗi vai trò phụ "A,B" thành mảng, bỏ trùng và khoảng trắng.</summary>
    public static string[] TachVaiTroPhu(string? vaiTroPhu)
        => string.IsNullOrWhiteSpace(vaiTroPhu)
            ? Array.Empty<string>()
            : vaiTroPhu
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
}

/// <summary>
/// Vai trò nội bộ của nhân viên doanh nghiệp (cột nhan_vien_dn.vai_tro_noi_bo):
/// HR đăng bài/lọc hồ sơ/gán mentor; Mentor hướng dẫn – duyệt nhật ký – chấm điểm;
/// CaHai dùng được cả hai (doanh nghiệp nhỏ).
/// </summary>
public static class VaiTroNoiBo
{
    public const string Hr = "HR";
    public const string Mentor = "Mentor";
    public const string CaHai = "CaHai";

    public static readonly string[] TatCa = { Hr, Mentor, CaHai };

    public static bool HopLe(string? giaTri)
        => giaTri is Hr or Mentor or CaHai;

    public static bool LaHr(string? giaTri)
        => giaTri is Hr or CaHai;

    public static bool LaMentor(string? giaTri)
        => giaTri is Mentor or CaHai;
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

/// <summary>Trạng thái đề xuất doanh nghiệp (CHECK constraint bảng de_xuat_doanh_nghiep).</summary>
public static class TrangThaiDeXuatDoanhNghiep
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string DaTuChoi = "DaTuChoi";

    public static readonly string[] TatCa = { ChoDuyet, DaDuyet, DaTuChoi };

    public static bool HopLe(string? giaTri) => giaTri is ChoDuyet or DaDuyet or DaTuChoi;
}

/// <summary>Loại người chấm của một thành phần điểm đợt (CHECK constraint bảng dot_thanh_phan_diem).</summary>
public static class LoaiNguoiChamDiem
{
    public const string DoanhNghiep = "DoanhNghiep";
    public const string GiangVienHD = "GiangVienHD";
    public const string HoiDong = "HoiDong";
    public const string TruongBoMon = "TruongBoMon";

    public static readonly string[] TatCa = { DoanhNghiep, GiangVienHD, HoiDong, TruongBoMon };

    public static bool HopLe(string? giaTri) => giaTri is DoanhNghiep or GiangVienHD or HoiDong or TruongBoMon;
}

/// <summary>Loại biểu mẫu báo cáo (CHECK constraint bảng bieu_mau).</summary>
public static class LoaiBieuMau
{
    public const string KeHoach = "KeHoach";
    public const string NhatKy = "NhatKy";
    public const string BaoCao = "BaoCao";
    public const string DanhGiaDn = "DanhGiaDn";
    public const string GiayGioiThieu = "GiayGioiThieu";

    public static readonly string[] TatCa = { KeHoach, NhatKy, BaoCao, DanhGiaDn, GiayGioiThieu };

    public static bool HopLe(string? giaTri) => giaTri is KeHoach or NhatKy or BaoCao or DanhGiaDn or GiayGioiThieu;
}

/// <summary>Nguồn tiếp nhận hồ sơ ứng tuyển (cột ho_so_ung_tuyen.nguon_tiep_nhan).</summary>
public static class NguonTiepNhan
{
    public const string Thuong = "Thuong";
    public const string RandomChotDanhSach = "RandomChotDanhSach";
    public const string ThemTrucTiep = "ThemTrucTiep";
    public const string DonLamThem = "DonLamThem";
    public const string DonDoiCho = "DonDoiCho";
}

/// <summary>Kênh gửi thư cho doanh nghiệp (CHECK constraint bảng lich_su_thu_dn).</summary>
public static class KenhGuiThu
{
    /// <summary>Gửi qua SMTP hệ thống hiện hành (IEmailSender).</summary>
    public const string HeThong = "HeThong";

    /// <summary>Người gửi tự gửi bằng hộp thư cá nhân qua mailto: — backend chỉ ghi lịch sử đã mở soạn mail.</summary>
    public const string MailCaNhan = "MailCaNhan";

    public static readonly string[] TatCa = { HeThong, MailCaNhan };

    public static bool HopLe(string? giaTri) => giaTri is HeThong or MailCaNhan;
}

/// <summary>Trạng thái một lần gửi thư (CHECK constraint bảng lich_su_thu_dn).</summary>
public static class TrangThaiGuiThu
{
    /// <summary>SMTP hệ thống gửi thành công.</summary>
    public const string DaGui = "DaGui";

    /// <summary>Kênh MailCaNhan: đã ghi lịch sử và mở trình soạn mail — KHÔNG khẳng định thư đã được gửi thật.</summary>
    public const string DaMoSoanMail = "DaMoSoanMail";

    /// <summary>Kênh HeThong thất bại (SMTP tắt/lỗi) — lịch sử vẫn được lưu để đối chiếu.</summary>
    public const string ChuaGuiDuocMail = "ChuaGuiDuocMail";

    public static readonly string[] TatCa = { DaGui, DaMoSoanMail, ChuaGuiDuocMail };

    public static bool HopLe(string? giaTri) => giaTri is DaGui or DaMoSoanMail or ChuaGuiDuocMail;
}

/// <summary>Mẫu thư doanh nghiệp (CHECK constraint bảng lich_su_thu_dn) + nội dung mẫu ở backend.</summary>
public static class MauThuDoanhNghiep
{
    public const string CamOnHopTac = "CamOnHopTac";
    public const string CamOnTiepNhanSV = "CamOnTiepNhanSV";
    public const string ThongBaoChung = "ThongBaoChung";
    public const string TuyChinh = "TuyChinh";

    public static readonly string[] TatCa = { CamOnHopTac, CamOnTiepNhanSV, ThongBaoChung, TuyChinh };

    public static bool HopLe(string? giaTri) => giaTri is CamOnHopTac or CamOnTiepNhanSV or ThongBaoChung or TuyChinh;

    public const string TieuDeCamOnHopTac = "Thư cảm ơn hợp tác đào tạo – {TenDoanhNghiep}";
    public const string NoiDungCamOnHopTac =
        "Kính gửi Quý công ty {TenDoanhNghiep},\n\n"
        + "Khoa Công nghệ thông tin, Trường Đại học Sư phạm Kỹ thuật – Đại học Đà Nẵng trân trọng cảm ơn Quý công ty đã tin tưởng, phối hợp và tạo điều kiện cho sinh viên của Khoa được thực tập, học tập thực tế tại doanh nghiệp trong thời gian qua.\n\n"
        + "Sự đồng hành của Quý công ty là nguồn động viên lớn đối với nhà trường và các em sinh viên trong quá trình học tập, rèn nghề. Khoa mong tiếp tục nhận được sự hợp tác của Quý công ty trong các đợt thực tập sắp tới.\n\n"
        + "Trân trọng cảm ơn Quý công ty.\n\n"
        + "{ChucVuNguoiGui} {TenNguoiGui}\nKhoa Công nghệ thông tin";

    public const string TieuDeCamOnTiepNhanSV = "Thư cảm ơn tiếp nhận sinh viên thực tập – {TenDoanhNghiep}";
    public const string NoiDungCamOnTiepNhanSV =
        "Kính gửi Quý công ty {TenDoanhNghiep},\n\n"
        + "Thay mặt Khoa Công nghệ thông tin, chúng tôi trân trọng cảm ơn Quý công ty đã tiếp nhận và tạo điều kiện cho sinh viên của Khoa được thực tập tại doanh nghiệp, được học hỏi kinh nghiệm thực tiễn và rèn luyện kỹ năng nghề nghiệp.\n\n"
        + "Khoa mong tiếp tục nhận được sự đồng hành của Quý công ty trong các đợt thực tập tiếp theo, và rất mong Quý công ty góp ý để nhà trường hoàn thiện hơn trong công tác đào tạo.\n\n"
        + "Trân trọng cảm ơn Quý công ty.\n\n"
        + "{ChucVuNguoiGui} {TenNguoiGui}\nKhoa Công nghệ thông tin";

    public const string TieuDeThongBaoChung = "Thông báo – {TenDoanhNghiep}";
    public const string NoiDungThongBaoChung =
        "Kính gửi Quý công ty {TenDoanhNghiep},\n\n"
        + "Khoa Công nghệ thông tin trân trọng thông báo đến Quý công ty về lịch trình thực tập của sinh viên Khoa tại doanh nghiệp trong thời gian tới. Đề nghị Quý công ty lưu ý các mốc thời gian quan trọng và phối hợp cùng Khoa trong quá trình tiếp nhận, hướng dẫn sinh viên thực tập.\n\n"
        + "Nếu có vướng mắc trong quá trình phối hợp, Quý công ty vui lòng liên hệ với Khoa để được hỗ trợ kịp thời.\n\n"
        + "Trân trọng thông báo.\n\n"
        + "{ChucVuNguoiGui} {TenNguoiGui}\nKhoa Công nghệ thông tin";
}

/// <summary>Trạng thái yêu cầu doanh nghiệp mở thêm chỉ tiêu (CHECK constraint bảng yeu_cau_them_slot).</summary>
public static class TrangThaiYeuCauThemSlot
{
    public const string ChoPhanHoi = "ChoPhanHoi";
    public const string DaChapNhan = "DaChapNhan";
    public const string DaTuChoi = "DaTuChoi";

    public static readonly string[] TatCa = { ChoPhanHoi, DaChapNhan, DaTuChoi };

    public static bool HopLe(string? giaTri) => giaTri is ChoPhanHoi or DaChapNhan or DaTuChoi;
}

/// <summary>Loại đơn của sinh viên (CHECK constraint bảng don_sv).</summary>
public static class LoaiDonSv
{
    public const string DoiCho = "DoiCho";
    public const string LamThemDNThu2 = "LamThemDNThu2";

    public static readonly string[] TatCa = { DoiCho, LamThemDNThu2 };

    public static bool HopLe(string? giaTri) => giaTri is DoiCho or LamThemDNThu2;
}

/// <summary>Trạng thái đơn SV (CHECK constraint bảng don_sv).</summary>
public static class TrangThaiDonSv
{
    public const string ChoDuyet = "ChoDuyet";
    public const string DaDuyet = "DaDuyet";
    public const string DaTuChoi = "DaTuChoi";

    public static readonly string[] TatCa = { ChoDuyet, DaDuyet, DaTuChoi };

    public static bool HopLe(string? giaTri) => giaTri is ChoDuyet or DaDuyet or DaTuChoi;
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

/// <summary>Loại bộ rubric (CHECK constraint bảng bo_rubric): DN chấm quá trình, GV chấm sản phẩm.</summary>
public static class LoaiRubric
{
    public const string DoanhNghiep = "DN";
    public const string GiangVien = "GV";

    public static readonly string[] TatCa = { DoanhNghiep, GiangVien };
}

/// <summary>
/// Loại học phần sinh viên đăng ký theo đợt (CHECK constraint bảng hoc_phan):
/// Học kỳ doanh nghiệp hoặc Thực tập tốt nghiệp.
/// </summary>
public static class LoaiHocPhan
{
    public const string HocKyDoanhNghiep = "HocKyDoanhNghiep";
    public const string ThucTapTotNghiep = "ThucTapTotNghiep";

    public static readonly string[] TatCa = { HocKyDoanhNghiep, ThucTapTotNghiep };

    public static bool HopLe(string? giaTri) => giaTri is HocKyDoanhNghiep or ThucTapTotNghiep;
}

/// <summary>Trạng thái đăng ký học phần (CHECK constraint bảng dang_ky_mon).</summary>
public static class TrangThaiDangKyMon
{
    public const string DaDangKy = "DaDangKy";
    public const string DaHuy = "DaHuy";

    public static readonly string[] TatCa = { DaDangKy, DaHuy };
}

/// <summary>Trạng thái bộ rubric (cột không có CHECK constraint nên dùng hằng số nội bộ).</summary>
public static class TrangThaiBoRubric
{
    public const string DangHoatDong = "DangHoatDong";
    public const string NgungHoatDong = "NgungHoatDong";

    public static readonly string[] TatCa = { DangHoatDong, NgungHoatDong };
}

/// <summary>Trạng thái phiếu đánh giá (CHECK constraint bảng danh_gia_thuc_tap / danh_gia_san_pham).</summary>
public static class TrangThaiDanhGia
{
    public const string ChuaCham = "ChuaCham";
    public const string DaCham = "DaCham";
    public const string DaXacNhan = "DaXacNhan";

    public static readonly string[] TatCa = { ChuaCham, DaCham, DaXacNhan };
}

/// <summary>Trạng thái khóa điểm tổng kết (CHECK constraint bảng diem_tong_ket).</summary>
public static class TrangThaiKhoaDiem
{
    public const string ChuaKhoa = "ChuaKhoa";
    public const string DaKhoa = "DaKhoa";

    public static readonly string[] TatCa = { ChuaKhoa, DaKhoa };
}

/// <summary>
/// Xếp loại điểm tổng kết (CHECK constraint bảng diem_tong_ket) theo ngưỡng đã chốt P4:
/// A ≥ 85, B ≥ 70, C ≥ 55, D ≥ 40, F &lt; 40; W = rút/ngừng, I = chưa đủ điểm.
/// </summary>
public static class XepLoai
{
    public const string A = "A";
    public const string B = "B";
    public const string C = "C";
    public const string D = "D";
    public const string F = "F";
    public const string W = "W";
    public const string I = "I";

    public const decimal NguongA = 85m;
    public const decimal NguongB = 70m;
    public const decimal NguongC = 55m;
    public const decimal NguongD = 40m;

    public static readonly string[] TatCa = { A, B, C, D, F, W, I };
}

/// <summary>Giới hạn nghiệp vụ P4 (tránh hard-code rải rác trong service).</summary>
public static class GioiHanP4
{
    /// <summary>Điểm mỗi tiêu chí rubric dùng thang 0–10.</summary>
    public const decimal DiemTieuChiNhoNhat = 0m;
    public const decimal DiemTieuChiLonNhat = 10m;

    /// <summary>Tổng trọng số các tiêu chí trong một bộ rubric phải bằng 100.</summary>
    public const int TongTrongSo = 100;

    /// <summary>Trọng số tối thiểu của một tiêu chí (0 nghĩa là tiêu chí vô nghĩa).</summary>
    public const int TrongSoTieuChiNhoNhat = 1;
    public const int TrongSoTieuChiLonNhat = 100;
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
    public const string HoSoCaNhan = "ho_so_ca_nhan";
    public const string HocPhan = "hoc_phan";
    public const string DangKyMon = "dang_ky_mon";
    public const string LanImport = "lan_import";

    // P3 — phiên thực tập, nhật ký, bài nộp, DN ngoài, hồ sơ SV
    public const string PhienOjt = "phien_ojt";
    public const string NhatKyTuan = "nhat_ky_tuan";
    public const string LichBaoCao = "lich_bao_cao";
    public const string BaiNop = "bai_nop";
    public const string ToTrinhDoanhNghiepNgoai = "to_trinh_doanh_nghiep_ngoai";
    public const string DeXuatDoanhNghiep = "de_xuat_doanh_nghiep";
    public const string DotThanhPhanDiem = "dot_thanh_phan_diem";
    public const string BieuMau = "bieu_mau";
    public const string MucBieuMau = "muc_bieu_mau";
    public const string HangDoiMail = "hang_doi_mail";
    public const string DiemThanhPhan = "diem_thanh_phan";
    public const string HoiDong = "hoi_dong";
    public const string HoiDongThanhVien = "hoi_dong_thanh_vien";
    public const string HoiDongSinhVien = "hoi_dong_sinh_vien";
    public const string DiemHoiDong = "diem_hoi_dong";
    public const string FeedbackDn = "feedback_dn";
    public const string LichSuThuDn = "lich_su_thu_dn";
    public const string YeuCauThemSlot = "yeu_cau_them_slot";
    public const string DonSv = "don_sv";
    public const string ChungChiNgoaiNgu = "chung_chi_ngoai_ngu";
    public const string KyNang = "ky_nang";
    public const string KinhNghiem = "kinh_nghiem";

    // P4 — rubric & chấm điểm
    public const string BoRubric = "bo_rubric";
    public const string TieuChiRubric = "tieu_chi_rubric";
    public const string DanhGiaThucTap = "danh_gia_thuc_tap";
    public const string DanhGiaSanPham = "danh_gia_san_pham";
    public const string DiemTongKet = "diem_tong_ket";

    // P5 — thông báo
    public const string ThongBao = "thong_bao";
}

/// <summary>Loại sự kiện của thông báo trong ứng dụng (P5.1).</summary>
public static class LoaiSuKienThongBao
{
    public const string MoiPhongVan = "MoiPhongVan";
    public const string KetQuaPhongVan = "KetQuaPhongVan";
    public const string BaiTuyenDungDuyet = "BaiTuyenDungDuyet";
    public const string BaiTuyenDungTraVe = "BaiTuyenDungTraVe";
    public const string NhatKyDuyet = "NhatKyDuyet";
    public const string NhatKyKhongDuyet = "NhatKyKhongDuyet";
    public const string NhatKyDuyetThay = "NhatKyDuyetThay";
    public const string NhacHanNop = "NhacHanNop";
    public const string CongBoDiem = "CongBoDiem";
    public const string LichBaoCao = "LichBaoCao";
    public const string HeThong = "HeThong";

    public static readonly string[] TatCa =
    {
        MoiPhongVan, KetQuaPhongVan, BaiTuyenDungDuyet, BaiTuyenDungTraVe,
        NhatKyDuyet, NhatKyKhongDuyet, NhatKyDuyetThay, NhacHanNop, CongBoDiem, LichBaoCao, HeThong
    };
}

/// <summary>Trạng thái hàng đợi gửi mail.</summary>
public static class TrangThaiHangDoiMail
{
    public const string ChoDuyet = "ChoDuyet";
    public const string GuiThanhCong = "GuiThanhCong";
    public const string DaThatBai = "DaThatBai";
}

/// <summary>Giới hạn nghiệp vụ P5.</summary>
public static class GioiHanP5
{
    /// <summary>Nhắc hạn nộp sớm trước số ngày này (nhắc 7 ngày + nhắc sát hạn 1 ngày).</summary>
    public const int SoNgayNhacHanNop = 7;

    /// <summary>Mốc nhắc sát hạn (ngày) — lần nhắc thứ hai gần hạn nộp.</summary>
    public const int SoNgayNhacHanNopGanNhat = 1;
}
