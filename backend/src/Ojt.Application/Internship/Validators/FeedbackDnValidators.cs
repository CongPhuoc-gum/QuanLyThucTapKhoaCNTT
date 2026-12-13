using FluentValidation;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship.Validators;

public class TaoFeedbackDnRequestValidator : AbstractValidator<TaoFeedbackDnRequest>
{
    public TaoFeedbackDnRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");
        RuleFor(x => x.DiemHaiLong).InclusiveBetween(1, 5)
            .WithMessage("Điểm hài lòng phải từ 1 đến 5.");
        RuleFor(x => x.NhanXet).MaximumLength(500).WithMessage("Nhận xét tối đa 500 ký tự.");
    }
}
