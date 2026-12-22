using Ojt.Application.Notifications.Dtos;

namespace Ojt.Infrastructure.Notifications;

/// <summary>Danh mục mẫu mail nghiệp vụ (định nghĩa một chỗ, API + form gửi dùng chung).</summary>
public static class MauMailCatalog
{
    public static readonly IReadOnlyList<MauMailResponse> TatCa = new List<MauMailResponse>
    {
        new()
        {
            MaMau = "MoiPhongVan", TenMau = "Mời phỏng vấn thực tập", NhomNguoiNhan = "SinhVien",
            TieuDeMau = "Mời phỏng vấn: {TenViTri}",
            NoiDungMau = "Bạn được mời phỏng vấn cho vị trí {TenViTri} tại {TenDoanhNghiep} vào lúc {ThoiGian}. Vui lòng chuẩn bị hồ sơ và xác nhận tham dự trên hệ thống.",
            UrlMacDinh = "/ung-tuyen",
            BienDung = new() { "{TenViTri}", "{TenDoanhNghiep}", "{ThoiGian}" }
        },
        new()
        {
            MaMau = "KetQuaPhongVan_Dat", TenMau = "Kết quả phỏng vấn — đạt/tiếp nhận", NhomNguoiNhan = "SinhVien",
            TieuDeMau = "Chúc mừng — bạn đã được tiếp nhận vị trí {TenViTri}",
            NoiDungMau = "Chúc mừng {TenNguoiNhan}, doanh nghiệp {TenDoanhNghiep} đã tiếp nhận bạn vào vị trí {TenViTri}. Mentor phụ trách: {TenMentor}. Vui lòng theo dõi phiên thực tập trên hệ thống để xem lịch và hướng dẫn tiếp theo.",
            UrlMacDinh = "/phien-ojt",
            BienDung = new() { "{TenNguoiNhan}", "{TenViTri}", "{TenDoanhNghiep}", "{TenMentor}" }
        },
        new()
        {
            MaMau = "KetQuaPhongVan_Khong", TenMau = "Kết quả phỏng vấn — chưa đạt", NhomNguoiNhan = "SinhVien",
            TieuDeMau = "Kết quả ứng tuyển vị trí {TenViTri}",
            NoiDungMau = "Cảm ơn {TenNguoiNhan} đã ứng tuyển vị trí {TenViTri} tại {TenDoanhNghiep}. Rất tiếc hồ sơ của bạn chưa phù hợp lần này. Hãy tiếp tục theo dõi các vị trí khác trên bảng tin thực tập.",
            UrlMacDinh = "/bang-tin",
            BienDung = new() { "{TenNguoiNhan}", "{TenViTri}", "{TenDoanhNghiep}" }
        },
        new()
        {
            MaMau = "NhacHanNopBai", TenMau = "Nhắc hạn nộp bài", NhomNguoiNhan = "SinhVien",
            TieuDeMau = "Nhắc nộp: {TieuDeLich}",
            NoiDungMau = "Lịch \"{TieuDeLich}\" sẽ hết hạn lúc {ThoiGian}. Vui lòng nộp bài trong mục Bài nộp theo lịch để không bị đánh dấu nộp muộn.",
            UrlMacDinh = "/bai-nop",
            BienDung = new() { "{TieuDeLich}", "{ThoiGian}" }
        },
        new()
        {
            MaMau = "NhacHanNopDiem", TenMau = "Nhắc hạn nộp điểm", NhomNguoiNhan = "GiangVien",
            TieuDeMau = "Nhắc hạn nộp điểm: {TenDot}",
            NoiDungMau = "Đợt \"{TenDot}\" hết hạn nộp điểm lúc {ThoiGian}. Vui lòng hoàn tất chấm điểm/chốt điểm trước hạn trên hệ thống.",
            UrlMacDinh = "/diem-tong-ket",
            BienDung = new() { "{TenDot}", "{ThoiGian}" }
        },
        new()
        {
            MaMau = "CapTaiKhoanDn", TenMau = "Cấp tài khoản doanh nghiệp", NhomNguoiNhan = "DoanhNghiep",
            TieuDeMau = "Tài khoản truy cập hệ thống thực tập OJT",
            NoiDungMau = "Xin chào {TenNguoiNhan},\n\nDoanh nghiệp {TenDoanhNghiep} đã được cấp tài khoản trên hệ thống thực tập OJT của Khoa Công nghệ thông tin.\nTài khoản đăng nhập: {EmailDangNhap}\nMật khẩu mặc định: {MatKhauMacDinh}\n\nVui lòng đăng nhập bằng email trên và đổi mật khẩu ngay sau lần đăng nhập đầu tiên tại mục \"Tài khoản của tôi\".\nNếu xảy ra lỗi đăng nhập, xin liên hệ giáo vụ phụ trách thực tập.",
            UrlMacDinh = "/tai-khoan",
            BienDung = new() { "{TenNguoiNhan}", "{TenDoanhNghiep}", "{EmailDangNhap}", "{MatKhauMacDinh}" }
        },
        new()
        {
            MaMau = "ThuCamOnDn", TenMau = "Thư cảm ơn doanh nghiệp", NhomNguoiNhan = "DoanhNghiep",
            TieuDeMau = "Cảm ơn doanh nghiệp — Đề xuất hợp tác thực tập OJT đã được duyệt",
            NoiDungMau = "Kính gửi {TenDoanhNghiep},\n\nKhoa Công nghệ thông tin cảm ơn doanh nghiệp đã quan tâm và đồng ý hợp tác trong chương trình thực tập (OJT) cho sinh viên. Đề xuất ghi nhận doanh nghiệp đã được Khoa phê duyệt.\n\nGiáo vụ sẽ liên hệ để tạo hồ sơ doanh nghiệp trên hệ thống và cấp tài khoản cho đầu mối nhân sự của doanh nghiệp.\nTrân trọng cảm ơn sự đồng hành của doanh nghiệp.",
            UrlMacDinh = null,
            BienDung = new() { "{TenDoanhNghiep}" }
        },
        new()
        {
            MaMau = "CamOnMoThemSlot", TenMau = "Cảm ơn mở thêm chỉ tiêu tuyển dụng", NhomNguoiNhan = "DoanhNghiep",
            TieuDeMau = "Cảm ơn doanh nghiệp đã mở thêm chỉ tiêu — {TenViTri}",
            NoiDungMau = "Kính gửi {TenDoanhNghiep},\n\nKhoa Công nghệ thông tin cảm ơn doanh nghiệp đã đồng ý mở thêm {SoLuong} chỉ tiêu cho vị trí {TenViTri} (đợt {TenDot}). Sự hợp tác này tạo thêm cơ hội thực tập quý giá cho sinh viên Khoa.\n\nTrân trọng cảm ơn doanh nghiệp.",
            UrlMacDinh = "/bai-tuyen-dung",
            BienDung = new() { "{TenDoanhNghiep}", "{TenViTri}", "{SoLuong}", "{TenDot}" }
        },
        new()
        {
            MaMau = "KhoaTaiKhoan", TenMau = "Thông báo khóa tài khoản", NhomNguoiNhan = "CaNhan",
            TieuDeMau = "Thông báo về tài khoản hệ thống OJT",
            NoiDungMau = "Xin chào {TenNguoiNhan}, tài khoản của bạn tạm thời không đăng nhập được do: {LyDo}. Vui lòng liên hệ giáo vụ Khoa để được hỗ trợ.",
            UrlMacDinh = null,
            BienDung = new() { "{TenNguoiNhan}", "{LyDo}" }
        },
        new()
        {
            MaMau = "NhatKyChoDuyet", TenMau = "Nhắc duyệt nhật ký tuần", NhomNguoiNhan = "GiangVien",
            TieuDeMau = "Nhật ký tuần chờ duyệt: {TenNguoiNhan}",
            NoiDungMau = "Sinh viên {TenNguoiNhan} đang có nhật ký tuần chờ duyệt. Vui lòng vào mục Việc cần xử lý để duyệt khi mentor quá hạn hoặc cần xác nhận thêm.",
            UrlMacDinh = "/can-xu-ly",
            BienDung = new() { "{TenNguoiNhan}" }
        },
        new()
        {
            MaMau = "CongBoDiem", TenMau = "Công bố điểm tổng kết", NhomNguoiNhan = "SinhVien",
            TieuDeMau = "Đã công bố điểm đợt {TenDot}",
            NoiDungMau = "Điểm tổng kết đợt \"{TenDot}\" đã được công bố. Vui lòng đăng nhập và xem tại mục Điểm của tôi. Nếu có thắc mắc, liên hệ giảng viên phụ trách phiên thực tập.",
            UrlMacDinh = "/diem-cua-toi",
            BienDung = new() { "{TenDot}" }
        }
    };

    /// <summary>Điền biến {..} trong mẫu bằng các giá trị được cung cấp (thiếu biến thì giữ nguyên chữ gốc).</summary>
    public static string DienBien(string mau, IReadOnlyDictionary<string, string?> bien)
    {
        if (string.IsNullOrEmpty(mau)) return string.Empty;
        var ketQua = mau;
        foreach (var (khoa, giaTri) in bien)
        {
            if (!string.IsNullOrWhiteSpace(khoa) && giaTri is not null)
                ketQua = ketQua.Replace(khoa, giaTri, StringComparison.OrdinalIgnoreCase);
        }
        return ketQua;
    }
}
