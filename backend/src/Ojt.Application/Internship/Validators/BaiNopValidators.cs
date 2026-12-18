using FluentValidation;
using Ojt.Application.Internship.Dtos;

namespace Ojt.Application.Internship.Validators;

public class TaoBaiNopRequestValidator : AbstractValidator<TaoBaiNopRequest>
{
    private static readonly string[] DuoiChoPhep = { ".pdf", ".doc", ".docx", ".png", ".jpg", ".jpeg", ".zip" };

    public TaoBaiNopRequestValidator()
    {
        RuleFor(x => x.MaPhien).NotEmpty().WithMessage("Phiên thực tập không được để trống.");
        RuleFor(x => x.MaLich).NotEmpty().WithMessage("Lịch nộp không được để trống.");

        RuleFor(x => x.TenGocFile)
            .NotEmpty().WithMessage("Tên file không được để trống.")
            .MaximumLength(150).WithMessage("Tên file tối đa 150 ký tự.")
            .Must(f => DuoiChoPhep.Contains(Path.GetExtension(f ?? string.Empty).ToLowerInvariant()))
            .WithMessage("Chỉ chấp nhận file .pdf/.doc/.docx/.png/.jpg/.jpeg/.zip.");

        RuleFor(x => x.UrlFile)
            .MaximumLength(255).WithMessage("Đường dẫn file tối đa 255 ký tự.");
    }
}

public class ChamBaiNopRequestValidator : AbstractValidator<ChamBaiNopRequest>
{
    public ChamBaiNopRequestValidator()
    {
        RuleFor(x => x.Diem)
            .InclusiveBetween(0, 10)
            .WithMessage("Điểm phải nằm trong khoảng 0 đến 10.");

        RuleFor(x => x.NhanXet)
            .MaximumLength(1000).WithMessage("Nhận xét tối đa 1000 ký tự.");
    }
}
