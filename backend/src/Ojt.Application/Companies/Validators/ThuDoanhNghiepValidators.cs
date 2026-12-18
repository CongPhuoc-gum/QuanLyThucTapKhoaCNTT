using FluentValidation;
using Ojt.Application.Companies.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Companies.Validators;

public class GuiThuDoanhNghiepRequestValidator : AbstractValidator<GuiThuDoanhNghiepRequest>
{
    public GuiThuDoanhNghiepRequestValidator()
    {
        RuleFor(x => x.MaDoanhNghiep).NotEmpty().WithMessage("Doanh nghiệp không được để trống.");

        RuleFor(x => x.MauThu).NotEmpty().WithMessage("Mẫu thư không được để trống.")
            .Must(v => MauThuDoanhNghiep.HopLe(v))
            .WithMessage("Mẫu thư phải là CamOnHopTac, CamOnTiepNhanSV, ThongBaoChung hoặc TuyChinh.");

        RuleFor(x => x.TieuDe).NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(255).WithMessage("Tiêu đề tối đa 255 ký tự.");

        RuleFor(x => x.NoiDung).NotEmpty().WithMessage("Nội dung thư không được để trống.")
            .MaximumLength(4000).WithMessage("Nội dung thư tối đa 4000 ký tự.");

        RuleFor(x => x.EmailDich)
            .MaximumLength(150).WithMessage("Email đích tối đa 150 ký tự.")
            .EmailAddress().WithMessage("Email đích không hợp lệ.")
            .When(x => !string.IsNullOrWhiteSpace(x.EmailDich));

        RuleFor(x => x.Kenh).NotEmpty().WithMessage("Kênh gửi không được để trống.")
            .Must(v => KenhGuiThu.HopLe(v))
            .WithMessage("Kênh gửi phải là HeThong hoặc MailCaNhan.");
    }
}
