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
        RuleFor(x => x.MaMuc).MaximumLength(36).WithMessage("Mã mục tối đa 36 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
        RuleFor(x => x.ThuTu).GreaterThanOrEqualTo(0).WithMessage("Thứ tự không được âm.");
    }
}

public class MucBieuMauRequestValidator : AbstractValidator<MucBieuMauRequest>
{
    public MucBieuMauRequestValidator()
    {
        RuleFor(x => x.TenMuc).NotEmpty().WithMessage("Tên mục không được để trống.")
            .MaximumLength(150).WithMessage("Tên mục tối đa 150 ký tự.");
        RuleFor(x => x.LoaiMon).MaximumLength(30).WithMessage("Loại môn tối đa 30 ký tự.");
        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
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
