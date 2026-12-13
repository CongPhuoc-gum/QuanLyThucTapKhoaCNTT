using FluentValidation;
using Ojt.Application.Internship.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Internship.Validators;

public class TaoLichBaoCaoRequestValidator : AbstractValidator<TaoLichBaoCaoRequest>
{
    public TaoLichBaoCaoRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.Loai).NotEmpty().WithMessage("Loại lịch không được để trống.")
            .Must(l => LoaiLichBaoCao.TatCa.Contains(l)).WithMessage("Loại lịch không hợp lệ.");

        RuleFor(x => x.TieuDe).NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(150).WithMessage("Tiêu đề tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
        RuleFor(x => x.FileMauUrl).MaximumLength(255).WithMessage("Đường dẫn file mẫu tối đa 255 ký tự.");

        RuleFor(x => x.HanNop)
            .Must(h => h != default).WithMessage("Hạn nộp không được để trống.");

        RuleFor(x => x)
            .Must(x => !x.NgayBatDauNop.HasValue
                       || x.NgayBatDauNop.Value <= DateOnly.FromDateTime(x.HanNop))
            .WithMessage("Ngày bắt đầu nộp phải trước hoặc bằng hạn nộp.")
            .OverridePropertyName("ngayBatDauNop");
    }
}

public class SuaLichBaoCaoRequestValidator : AbstractValidator<SuaLichBaoCaoRequest>
{
    public SuaLichBaoCaoRequestValidator()
    {
        RuleFor(x => x.Loai).NotEmpty().WithMessage("Loại lịch không được để trống.")
            .Must(l => LoaiLichBaoCao.TatCa.Contains(l)).WithMessage("Loại lịch không hợp lệ.");

        RuleFor(x => x.TieuDe).NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(150).WithMessage("Tiêu đề tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
        RuleFor(x => x.FileMauUrl).MaximumLength(255).WithMessage("Đường dẫn file mẫu tối đa 255 ký tự.");

        RuleFor(x => x.HanNop)
            .Must(h => h != default).WithMessage("Hạn nộp không được để trống.");

        RuleFor(x => x)
            .Must(x => !x.NgayBatDauNop.HasValue
                       || x.NgayBatDauNop.Value <= DateOnly.FromDateTime(x.HanNop))
            .WithMessage("Ngày bắt đầu nộp phải trước hoặc bằng hạn nộp.")
            .OverridePropertyName("ngayBatDauNop");
    }
}

public class TaoLichCaNhanRequestValidator : AbstractValidator<TaoLichCaNhanRequest>
{
    public TaoLichCaNhanRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.Loai).NotEmpty().WithMessage("Loại lịch không được để trống.")
            .Must(l => LoaiLichBaoCao.TatCa.Contains(l)).WithMessage("Loại lịch không hợp lệ.");

        RuleFor(x => x.TieuDe).NotEmpty().WithMessage("Tiêu đề không được để trống.")
            .MaximumLength(150).WithMessage("Tiêu đề tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
        RuleFor(x => x.FileMauUrl).MaximumLength(255).WithMessage("Đường dẫn file mẫu tối đa 255 ký tự.");

        RuleFor(x => x.HanNop)
            .Must(h => h != default).WithMessage("Hạn nộp không được để trống.");

        RuleFor(x => x)
            .Must(x => !x.NgayBatDauNop.HasValue
                       || x.NgayBatDauNop.Value <= DateOnly.FromDateTime(x.HanNop))
            .WithMessage("Ngày bắt đầu nộp phải trước hoặc bằng hạn nộp.")
            .OverridePropertyName("ngayBatDauNop");
    }
}

public class DoiKhoaLichBaoCaoRequestValidator : AbstractValidator<DoiKhoaLichBaoCaoRequest>
{
    public DoiKhoaLichBaoCaoRequestValidator()
    {
        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}
