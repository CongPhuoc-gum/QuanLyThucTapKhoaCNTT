using FluentValidation;
using Ojt.Application.Users.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Users.Validators;

public class TaoNguoiDungRequestValidator : AbstractValidator<TaoNguoiDungRequest>
{
    public TaoNguoiDungRequestValidator()
    {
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
            .Must(x => x.VaiTro != VaiTro.GiangVien || !string.IsNullOrWhiteSpace(x.HoSo?.MaSoGiangVien))
            .WithMessage("Mã số giảng viên không được để trống.")
            .OverridePropertyName("hoSo.maSoGiangVien");

        RuleFor(x => x)
            .Must(x => x.VaiTro != VaiTro.GiaoVu || !string.IsNullOrWhiteSpace(x.HoSo?.MaSoCanBo))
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
            .Must(e => e.Trim().ToLower().EndsWith("@gv.ute.udn.vn"))
            .WithMessage("Email giảng viên phải có đuôi @gv.ute.udn.vn.")
            .When(x => x.VaiTro == VaiTro.GiangVien);
    }
}

public class SuaNguoiDungRequestValidator : AbstractValidator<SuaNguoiDungRequest>
{
    public SuaNguoiDungRequestValidator()
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.")
            .MaximumLength(100).WithMessage("Họ tên tối đa 100 ký tự.");

        RuleFor(x => x.SoDienThoai)
            .Matches(@"^[0-9]{10,11}$").WithMessage("Số điện thoại phải gồm 10-11 chữ số.")
            .When(x => !string.IsNullOrWhiteSpace(x.SoDienThoai));
    }
}
