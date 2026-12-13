using FluentValidation;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Validators;

public class TaoYeuCauThemSlotRequestValidator : AbstractValidator<TaoYeuCauThemSlotRequest>
{
    public TaoYeuCauThemSlotRequestValidator()
    {
        RuleFor(x => x.SoLuongCanThem).GreaterThan(0).WithMessage("Số lượng cần thêm phải lớn hơn 0.");
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class PhanHoiYeuCauRequestValidator : AbstractValidator<PhanHoiYeuCauRequest>
{
    public PhanHoiYeuCauRequestValidator()
    {
        RuleFor(x => x.SoLuongThem)
            .Must(v => v.HasValue && v.Value > 0)
            .WithMessage("Số lượng mở thêm thực tế phải lớn hơn 0.")
            .When(x => x.ChapNhan)
            .OverridePropertyName("soLuongThem");

        RuleFor(x => x.LyDo)
            .NotEmpty().WithMessage("Lý do từ chối không được để trống.")
            .MaximumLength(500).WithMessage("Lý do tối đa 500 ký tự.")
            .When(x => !x.ChapNhan)
            .OverridePropertyName("lyDo");
    }
}

public class TaoDonSvRequestValidator : AbstractValidator<TaoDonSvRequest>
{
    public TaoDonSvRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.LoaiDon).NotEmpty().WithMessage("Loại đơn không được để trống.")
            .Must(v => LoaiDonSv.HopLe(v))
            .WithMessage("Loại đơn phải là DoiCho hoặc LamThemDNThu2.");

        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Lý do không được để trống.")
            .MaximumLength(1000).WithMessage("Lý do tối đa 1000 ký tự.");

        RuleFor(x => x.MaBaiDnMoi)
            .NotEmpty().WithMessage("Đổi chỗ bắt buộc chọn tin đích để trừ chỉ tiêu.")
            .When(x => x.LoaiDon == LoaiDonSv.DoiCho)
            .OverridePropertyName("maBaiDnMoi");

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.MaBaiDnMoi) || !string.IsNullOrWhiteSpace(x.TenDnMoi))
            .WithMessage("Làm thêm DN thứ 2 cần chọn tin đích hoặc khai tên doanh nghiệp mới.")
            .When(x => x.LoaiDon == LoaiDonSv.LamThemDNThu2)
            .OverridePropertyName("maBaiDnMoi");
    }
}

public class TuChoiDonSvRequestValidator : AbstractValidator<TuChoiDonSvRequest>
{
    public TuChoiDonSvRequestValidator()
    {
        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Lý do từ chối không được để trống.")
            .MaximumLength(500).WithMessage("Lý do từ chối tối đa 500 ký tự.");
    }
}
