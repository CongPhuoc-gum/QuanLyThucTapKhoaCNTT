using FluentValidation;
using Ojt.Application.Scoring.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Scoring.Validators;

public class TieuChiRubricRequestValidator : AbstractValidator<TieuChiRubricRequest>
{
    public TieuChiRubricRequestValidator()
    {
        RuleFor(x => x.TenTieuChi)
            .NotEmpty().WithMessage("Tên tiêu chí không được để trống.")
            .MaximumLength(150).WithMessage("Tên tiêu chí tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tiêu chí tối đa 500 ký tự.");

        RuleFor(x => x.TrongSo)
            .InclusiveBetween(GioiHanP4.TrongSoTieuChiNhoNhat, GioiHanP4.TrongSoTieuChiLonNhat)
            .WithMessage($"Trọng số tiêu chí phải từ {GioiHanP4.TrongSoTieuChiNhoNhat} đến {GioiHanP4.TrongSoTieuChiLonNhat}.");
    }
}

public class TaoBoRubricRequestValidator : AbstractValidator<TaoBoRubricRequest>
{
    public TaoBoRubricRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.Loai)
            .NotEmpty().WithMessage("Loại rubric không được để trống.")
            .Must(l => LoaiRubric.TatCa.Contains(l)).WithMessage("Loại rubric phải là DN hoặc GV.");

        RuleFor(x => x.TenBo)
            .NotEmpty().WithMessage("Tên bộ rubric không được để trống.")
            .MaximumLength(150).WithMessage("Tên bộ rubric tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");

        RuleFor(x => x.TrangThai)
            .Must(t => string.IsNullOrWhiteSpace(t) || TrangThaiBoRubric.TatCa.Contains(t))
            .WithMessage("Trạng thái bộ rubric không hợp lệ.");

        RuleFor(x => x.TieuChis)
            .NotEmpty().WithMessage("Bộ rubric phải có ít nhất một tiêu chí.");

        RuleForEach(x => x.TieuChis).SetValidator(new TieuChiRubricRequestValidator());

        RuleFor(x => x.TieuChis)
            .Must(ds => ds.Sum(t => t.TrongSo) == GioiHanP4.TongTrongSo)
            .WithMessage($"Tổng trọng số các tiêu chí phải bằng {GioiHanP4.TongTrongSo}.")
            .When(x => x.TieuChis.Count > 0)
            .OverridePropertyName("tieuChis");

        RuleFor(x => x.TieuChis)
            .Must(ds => ds.Select(t => t.TenTieuChi.Trim().ToLowerInvariant()).Distinct().Count() == ds.Count)
            .WithMessage("Tên tiêu chí không được trùng nhau trong cùng một bộ rubric.")
            .When(x => x.TieuChis.Count > 0)
            .OverridePropertyName("tieuChis");
    }
}

public class SuaBoRubricRequestValidator : AbstractValidator<SuaBoRubricRequest>
{
    public SuaBoRubricRequestValidator()
    {
        RuleFor(x => x.TenBo)
            .NotEmpty().WithMessage("Tên bộ rubric không được để trống.")
            .MaximumLength(150).WithMessage("Tên bộ rubric tối đa 150 ký tự.");

        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");

        When(x => x.TieuChis is not null, () =>
        {
            RuleFor(x => x.TieuChis!)
                .NotEmpty().WithMessage("Danh sách tiêu chí thay thế không được rỗng.");

            RuleForEach(x => x.TieuChis!).SetValidator(new TieuChiRubricRequestValidator());

            RuleFor(x => x.TieuChis!)
                .Must(ds => ds.Sum(t => t.TrongSo) == GioiHanP4.TongTrongSo)
                .WithMessage($"Tổng trọng số các tiêu chí phải bằng {GioiHanP4.TongTrongSo}.")
                .When(x => x.TieuChis!.Count > 0)
                .OverridePropertyName("tieuChis");

            RuleFor(x => x.TieuChis!)
                .Must(ds => ds.Select(t => t.TenTieuChi.Trim().ToLowerInvariant()).Distinct().Count() == ds.Count)
                .WithMessage("Tên tiêu chí không được trùng nhau trong cùng một bộ rubric.")
                .When(x => x.TieuChis!.Count > 0)
                .OverridePropertyName("tieuChis");
        });
    }
}

public class DoiTrangThaiBoRubricRequestValidator : AbstractValidator<DoiTrangThaiBoRubricRequest>
{
    public DoiTrangThaiBoRubricRequestValidator()
    {
        RuleFor(x => x.TrangThai)
            .NotEmpty().WithMessage("Trạng thái không được để trống.")
            .Must(t => TrangThaiBoRubric.TatCa.Contains(t))
            .WithMessage("Trạng thái bộ rubric phải là DangHoatDong hoặc NgungHoatDong.");
    }
}
