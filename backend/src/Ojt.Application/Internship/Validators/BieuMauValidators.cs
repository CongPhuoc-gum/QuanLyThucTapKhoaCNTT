using FluentValidation;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Internship.Validators;

public class TaoBieuMauRequestValidator : AbstractValidator<TaoBieuMauRequest>
{
    public TaoBieuMauRequestValidator()
    {
        RuleFor(x => x.TenBieuMau).NotEmpty().WithMessage("Tên biểu mẫu không được để trống.")
            .MaximumLength(150).WithMessage("Tên biểu mẫu tối đa 150 ký tự.");

        RuleFor(x => x.Loai).NotEmpty().WithMessage("Loại biểu mẫu không được để trống.")
            .Must(v => LoaiBieuMau.HopLe(v))
            .WithMessage("Loại biểu mẫu phải là KeHoach, NhatKy, BaoCao, DanhGiaDn hoặc GiayGioiThieu.");

        RuleFor(x => x.FileUrl).MaximumLength(255).WithMessage("Link biểu mẫu tối đa 255 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
        RuleFor(x => x.ThuTu).GreaterThanOrEqualTo(0).WithMessage("Thứ tự không được âm.");
    }
}

public class SuaBieuMauRequestValidator : AbstractValidator<SuaBieuMauRequest>
{
    public SuaBieuMauRequestValidator()
    {
        Include(new TaoBieuMauRequestValidator());
    }
}
