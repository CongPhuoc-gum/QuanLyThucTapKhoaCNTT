using FluentValidation;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship.Validators;

public class TaoBaiNopRequestValidator : AbstractValidator<TaoBaiNopRequest>
{
    private static readonly string[] DuoiChoPhep = { ".pdf", ".png", ".jpg", ".jpeg" };

    public TaoBaiNopRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");
        RuleFor(x => x.MaLich).NotEmpty().WithMessage("Lịch nộp không được để trống.");

        RuleFor(x => x.TenGocFile)
            .NotEmpty().WithMessage("Tên file không được để trống.")
            .MaximumLength(150).WithMessage("Tên file tối đa 150 ký tự.")
            .Must(f => DuoiChoPhep.Contains(Path.GetExtension(f ?? string.Empty).ToLowerInvariant()))
            .WithMessage("Chỉ chấp nhận file .pdf/.png/.jpg/.jpeg.");

        RuleFor(x => x.UrlFile)
            .NotEmpty().WithMessage("Đường dẫn file không được để trống.")
            .MaximumLength(255).WithMessage("Đường dẫn file tối đa 255 ký tự.");
    }
}

public class DuyetBaiNopRequestValidator : AbstractValidator<DuyetBaiNopRequest>
{
    public DuyetBaiNopRequestValidator()
    {
        RuleFor(x => x.NhanXet).MaximumLength(1000).WithMessage("Nhận xét tối đa 1000 ký tự.");

        RuleFor(x => x.NhanXet)
            .NotEmpty()
            .WithMessage("Phải ghi nhận xét khi không duyệt bài nộp.")
            .When(x => !x.Duyet)
            .OverridePropertyName("nhanXet");
    }
}
