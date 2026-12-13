using Microsoft.EntityFrameworkCore;
using Ojt.Application.Common;
using Ojt.Domain.Constants;
using Ojt.Domain.Entities;

namespace Ojt.Infrastructure.Companies;

/// <summary>
/// Helper dùng chung (Đợt 1) cho cấp tài khoản nhân viên DN: chuẩn hoá MST,
/// tra giáo vụ cấp tài khoản và gửi mail tài khoản (lỗi mail không hỏng nghiệp vụ).
/// </summary>
internal static class NhanVienDnAccountHelper
{
    /// <summary>Chuẩn hoá mã số thuế: bỏ khoảng trắng/gạch nối, viết hoa.</summary>
    public static string ChuanHoaMaSoThue(string? maSoThue)
        => string.IsNullOrWhiteSpace(maSoThue)
            ? string.Empty
            : string.Concat(maSoThue.Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();

    /// <summary>Giáo vụ đang đăng nhập (nếu có) để lưu vết cấp tài khoản, như UserService/PhienOjtService.</summary>
    public static async Task<string?> LayMaGiaoVuCapAsync(
        IAppDbContext db, ICurrentUser currentUser, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(VaiTro.GiaoVu)) return null;

        return await db.GiaoVus
            .Where(g => g.MaNguoiDung == currentUser.MaNguoiDung)
            .Select(g => (string?)g.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// Tạo entity nguoi_dung (vai trò NhanVienDN, mật khẩu mặc định đã hash) + nhan_vien_dn tương ứng.
    /// Chưa lưu DB — nơi gọi quyết định SaveChanges một lần.
    /// </summary>
    public static (NguoiDung NguoiDung, NhanVienDn NhanVien) TaoTaiKhoanNhanVienDn(
        string hoTen,
        string email,
        string? dienThoai,
        string vaiTroNoiBo,
        string maDoanhNghiep,
        string matKhauHash,
        string? maGiaoVuCap)
    {
        var now = DateTime.UtcNow;
        var nguoiDung = new NguoiDung
        {
            HoTen = string.IsNullOrWhiteSpace(hoTen) ? email : hoTen.Trim(),
            Email = email.Trim().ToLowerInvariant(),
            VaiTro = VaiTro.NhanVienDN,
            MatKhauHash = matKhauHash,
            // Như UserService: dùng ngay mật khẩu mặc định, người dùng tự đổi sau.
            PhaiDoiMatKhau = false,
            SoDienThoai = string.IsNullOrWhiteSpace(dienThoai) ? null : dienThoai.Trim(),
            TrangThai = TrangThaiNguoiDung.HoatDong,
            MaGiaoVuCap = maGiaoVuCap,
            NgayCapTaiKhoan = DateOnly.FromDateTime(now),
            NgayTao = now
        };

        var nhanVien = new NhanVienDn
        {
            MaDoanhNghiep = maDoanhNghiep,
            MaNguoiDung = nguoiDung.Id,
            NguoiDung = nguoiDung,
            VaiTroNoiBo = vaiTroNoiBo
        };

        return (nguoiDung, nhanVien);
    }

    /// <summary>
    /// Gửi mail tài khoản riêng cho từng nhân viên DN (chỉ gồm email đăng nhập + mật khẩu mặc định +
    /// hướng dẫn). Lỗi mail bị nuốt tại đây để không hỏng nghiệp vụ đã lưu.
    /// </summary>
    public static async Task<bool> GuiMailTaiKhoanAsync(
        IEmailSender email,
        string denEmail,
        string hoTen,
        string matKhauMacDinh,
        string tenDoanhNghiep,
        CancellationToken cancellationToken)
    {
        try
        {
            return await email.GuiAsync(
                denEmail,
                "Tài khoản truy cập hệ thống thực tập OJT",
                $"Xin chào {hoTen},\n\n"
                + $"Doanh nghiệp {tenDoanhNghiep} đã được cấp tài khoản trên hệ thống thực tập OJT của Khoa Công nghệ thông tin.\n"
                + $"Tài khoản đăng nhập: {denEmail}\n"
                + $"Mật khẩu mặc định: {matKhauMacDinh}\n\n"
                + "Vui lòng đăng nhập bằng email trên và đổi mật khẩu ngay sau lần đăng nhập đầu tiên tại mục \"Tài khoản của tôi\".\n"
                + "Nếu xảy ra lỗi đăng nhập, xin liên hệ giáo vụ phụ trách thực tập.",
                cancellationToken);
        }
        catch
        {
            return false;
        }
    }
}
