using FluentValidation;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Users.Validators;

public class TaoNguoiDungRequestValidator : AbstractValidator<TaoNguoiDungRequest>
{
    private readonly bool _choPhepTuSinhMaSo;

    /// <param name="choPhepTuSinhMaSo">
    /// Import hàng loạt cho phép bỏ trống mã số giảng viên/giáo vụ: service sẽ sinh mã
    /// tạm từ phần trước @ của email (file gốc của Khoa chưa có mã số chính thức).
    /// </param>
    public TaoNguoiDungRequestValidator(bool choPhepTuSinhMaSo = false)
    {
        _choPhepTuSinhMaSo = choPhepTuSinhMaSo;
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.")
            .MaximumLength(100).WithMessage("Họ tên tối đa 100 ký tự.");

        RuleFor(x => x.Email).NotEmpty().WithMessage("Email không được để trống.")
            .EmailAddress().WithMessage("Email không đúng định dạng.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.");

        RuleFor(x => x.VaiTro).NotEmpty().WithMessage("Vai trò không được để trống.")
            .Must(v => VaiTro.TatCa.Contains(v)).WithMessage("Vai trò không hợp lệ.");

        RuleFor(x => x.MatKhau)
            .MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự.")
            .MaximumLength(72).WithMessage("Mật khẩu tối đa 72 ký tự.")
            .When(x => !string.IsNullOrWhiteSpace(x.MatKhau));

        RuleFor(x => x.SoDienThoai)
            .Matches(@"^[0-9]{10,11}$").WithMessage("Số điện thoại phải gồm 10-11 chữ số.")
            .When(x => !string.IsNullOrWhiteSpace(x.SoDienThoai));

        RuleFor(x => x.Cccd)
            .Matches(@"^[0-9]{12}$").WithMessage("CCCD phải gồm 12 chữ số.")
            .When(x => !string.IsNullOrWhiteSpace(x.Cccd));

        // Ràng buộc hồ sơ theo vai trò (null-safe: thiếu hồ sơ -> lỗi 422, không nổ NRE)
        RuleFor(x => x)
            .Must(x => x.VaiTro != VaiTro.SinhVien || !string.IsNullOrWhiteSpace(x.HoSo?.MaSoSinhVien))
            .WithMessage("Mã số sinh viên không được để trống.")
            .OverridePropertyName("hoSo.maSoSinhVien");

        RuleFor(x => x)
            .Must(x => x.VaiTro != VaiTro.GiangVien || _choPhepTuSinhMaSo || !string.IsNullOrWhiteSpace(x.HoSo?.MaSoGiangVien))
            .WithMessage("Mã số giảng viên không được để trống.")
            .OverridePropertyName("hoSo.maSoGiangVien");

        RuleFor(x => x)
            .Must(x => x.VaiTro != VaiTro.GiaoVu || _choPhepTuSinhMaSo || !string.IsNullOrWhiteSpace(x.HoSo?.MaSoCanBo))
            .WithMessage("Mã số cán bộ không được để trống.")
            .OverridePropertyName("hoSo.maSoCanBo");

        RuleFor(x => x)
            .Must(x => x.VaiTro != VaiTro.NhanVienDN || !string.IsNullOrWhiteSpace(x.HoSo?.MaDoanhNghiep))
            .WithMessage("Doanh nghiệp không được để trống.")
            .OverridePropertyName("hoSo.maDoanhNghiep");

        // Email theo quy ước trường (AGENTS.md mục 7)
        RuleFor(x => x.Email)
            .Must(e => e.Trim().ToLower().EndsWith("@sv.ute.udn.vn"))
            .WithMessage("Email sinh viên phải có đuôi @sv.ute.udn.vn.")
            .When(x => x.VaiTro == VaiTro.SinhVien);

        RuleFor(x => x.Email)
            .Must(e => e.Trim().ToLower().EndsWith("@gv.ute.udn.vn") || e.Trim().ToLower().EndsWith("@ute.udn.vn"))
            .WithMessage("Email giảng viên phải có đuôi @gv.ute.udn.vn hoặc @ute.udn.vn.")
            .When(x => x.VaiTro == VaiTro.GiangVien);
    }
}

/// <summary>
/// Kiểm tra từng dòng của file import trước khi tạo tài khoản.
/// Dùng lại toàn bộ quy tắc của <see cref="TaoNguoiDungRequestValidator"/> để file Excel
/// và form cấp tài khoản đơn lẻ có cùng một chuẩn dữ liệu.
/// </summary>
public class ImportNguoiDungRequestValidator : AbstractValidator<ImportNguoiDungRequest>
{
    public const int SoDongToiDa = 500;

    public ImportNguoiDungRequestValidator()
    {
        RuleFor(x => x.TenFile)
            .MaximumLength(255).WithMessage("Tên file tối đa 255 ký tự.");

        RuleFor(x => x.DanhSach)
            .NotEmpty().WithMessage("Danh sách người dùng không được để trống.")
            .Must(ds => ds == null || ds.Count <= SoDongToiDa)
            .WithMessage($"Mỗi lần chỉ import tối đa {SoDongToiDa} dòng.");

        RuleForEach(x => x.DanhSach)
            .SetValidator(new TaoNguoiDungRequestValidator(choPhepTuSinhMaSo: true));
    }
}

public class SuaNguoiDungRequestValidator : AbstractValidator<SuaNguoiDungRequest>
{
    public SuaNguoiDungRequestValidator()
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.")
            .MaximumLength(100).WithMessage("Họ tên tối đa 100 ký tự.");

        RuleFor(x => x.VaiTro)
            .Must(v => VaiTro.TatCa.Contains(v))
            .WithMessage("Vai trò chính không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.VaiTro));

        RuleFor(x => x.SoDienThoai)
            .Matches(@"^[0-9]{10,11}$").WithMessage("Số điện thoại phải gồm 10-11 chữ số.")
            .When(x => !string.IsNullOrWhiteSpace(x.SoDienThoai));
    }
}
