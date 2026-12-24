using FluentValidation;
using Ojt.Application.DeXuatDoanhNghiep.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.DeXuatDoanhNghiep.Validators;

public class TaoDeXuatDoanhNghiepRequestValidator : AbstractValidator<TaoDeXuatDoanhNghiepRequest>
{
    public TaoDeXuatDoanhNghiepRequestValidator()
    {
        RuleFor(x => x.TenDoanhNghiep).NotEmpty().WithMessage("Tên doanh nghiệp không được để trống.")
            .MaximumLength(150).WithMessage("Tên doanh nghiệp tối đa 150 ký tự.");

        RuleFor(x => x.MaSoThue).NotEmpty().WithMessage("Mã số thuế không được để trống.")
            .MaximumLength(20).WithMessage("Mã số thuế tối đa 20 ký tự.");

        RuleFor(x => x.DiaChi).MaximumLength(255).WithMessage("Địa chỉ tối đa 255 ký tự.");

        RuleFor(x => x.EmailLienHe)
            .MaximumLength(100).WithMessage("Email liên hệ tối đa 100 ký tự.")
            .EmailAddress().WithMessage("Email liên hệ không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailLienHe));

        RuleFor(x => x.DienThoaiLienHe).MaximumLength(15).WithMessage("Số điện thoại liên hệ tối đa 15 ký tự.");
        RuleFor(x => x.NguoiLienHe).MaximumLength(150).WithMessage("Người liên hệ tối đa 150 ký tự.");
        RuleFor(x => x.Website).MaximumLength(200).WithMessage("Website tối đa 200 ký tự.");

        // HR/Mentor không bắt buộc khi đề xuất — chỉ kiểm tra độ dài/định dạng khi có nhập.
        RuleFor(x => x.HoTenHr).MaximumLength(100).WithMessage("Họ tên HR tối đa 100 ký tự.");

        RuleFor(x => x.EmailHr)
            .MaximumLength(150).WithMessage("Email HR tối đa 150 ký tự.")
            .EmailAddress().WithMessage("Email HR không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailHr));

        RuleFor(x => x.DienThoaiHr).MaximumLength(15).WithMessage("Số điện thoại HR tối đa 15 ký tự.");
        RuleFor(x => x.HoTenMentor).MaximumLength(100).WithMessage("Họ tên mentor tối đa 100 ký tự.");

        RuleFor(x => x.EmailMentor)
            .MaximumLength(150).WithMessage("Email mentor tối đa 150 ký tự.")
            .EmailAddress().WithMessage("Email mentor không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailMentor));

        RuleFor(x => x.DienThoaiMentor).MaximumLength(15).WithMessage("Số điện thoại mentor tối đa 15 ký tự.");

        RuleFor(x => x.SoSvDuKien)
            .GreaterThanOrEqualTo(0).WithMessage("Số sinh viên dự kiến không được âm.")
            .When(x => x.SoSvDuKien.HasValue);

        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class TuChoiDeXuatDoanhNghiepRequestValidator : AbstractValidator<TuChoiDeXuatDoanhNghiepRequest>
{
    public TuChoiDeXuatDoanhNghiepRequestValidator()
    {
        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Lý do từ chối không được để trống.")
            .MaximumLength(500).WithMessage("Lý do từ chối tối đa 500 ký tự.");
    }
}

public class ThemNhanVienDnRequestValidator : AbstractValidator<ThemNhanVienDnRequest>
{
    public ThemNhanVienDnRequestValidator()
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.")
            .MaximumLength(100).WithMessage("Họ tên tối đa 100 ký tự.");

        RuleFor(x => x.Email).NotEmpty().WithMessage("Email không được để trống.")
            .MaximumLength(150).WithMessage("Email tối đa 150 ký tự.")
            .EmailAddress().WithMessage("Email không hợp lệ.");

        RuleFor(x => x.DienThoai).MaximumLength(15).WithMessage("Số điện thoại tối đa 15 ký tự.");

        RuleFor(x => x.VaiTroNoiBo)
            .Must(v => VaiTroNoiBo.HopLe(v))
            .WithMessage("Vai trò nội bộ phải là HR, Mentor hoặc CaHai.")
            .When(x => !string.IsNullOrWhiteSpace(x.VaiTroNoiBo));
    }
}
