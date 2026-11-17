using FluentValidation;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Validators;

public class NopHoSoRequestValidator : AbstractValidator<NopHoSoRequest>
{
    public NopHoSoRequestValidator()
    {
        RuleFor(x => x.MaBai).NotEmpty().WithMessage("Bài tuyển dụng không được để trống.");
    }
}

public class MoiPhongVanRequestValidator : AbstractValidator<MoiPhongVanRequest>
{
    public MoiPhongVanRequestValidator()
    {
        RuleFor(x => x.NgayPhongVan)
            .Must(t => t == default || t.Date >= DateTime.UtcNow.Date)
            .WithMessage("Ngày phỏng vấn không được ở quá khứ.")
            .OverridePropertyName("ngayPhongVan");

        RuleFor(x => x.HinhThuc)
            .Must(h => h is HinhThucPhongVan.Online or HinhThucPhongVan.TrucTiep)
            .WithMessage("Hình thức phỏng vấn chỉ nhận ONLINE hoặc TRUC_TIEP.");

        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class KetQuaPhongVanRequestValidator : AbstractValidator<KetQuaPhongVanRequest>
{
    public KetQuaPhongVanRequestValidator()
    {
        RuleFor(x => x.LyDoTuChoi)
            .NotEmpty().WithMessage("Lý do từ chối không được để trống.")
            .When(x => !x.TiepNhan);

        RuleFor(x => x.LyDoTuChoi)
            .MaximumLength(500).WithMessage("Lý do từ chối tối đa 500 ký tự.");

        RuleFor(x => x.KetQuaPhongVan).MaximumLength(500).WithMessage("Kết quả phỏng vấn tối đa 500 ký tự.");
    }
}
