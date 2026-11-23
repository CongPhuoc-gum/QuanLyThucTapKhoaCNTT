using FluentValidation;
using Ojt.Application.Audit.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Audit.Validators;

public class NhatKyHeThongQueryValidator : AbstractValidator<NhatKyHeThongQuery>
{
    private static readonly string[] HanhDongs =
    {
        HanhDong.Them, HanhDong.Sua, HanhDong.Xoa, HanhDong.GhiDe, HanhDong.MoHan, HanhDong.KhoaDiem
    };

    public NhatKyHeThongQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Trang phải lớn hơn hoặc bằng 1.");
        RuleFor(x => x.PageSize).InclusiveBetween(1, 200).WithMessage("Số dòng mỗi trang phải từ 1 đến 200.");

        RuleFor(x => x.HanhDong)
            .Must(h => string.IsNullOrWhiteSpace(h) || HanhDongs.Contains(h))
            .WithMessage("Hành động không hợp lệ.");

        RuleFor(x => x.TenBang).MaximumLength(50).WithMessage("Tên bảng tối đa 50 ký tự.");
        RuleFor(x => x.TuKhoa).MaximumLength(100).WithMessage("Từ khoá tối đa 100 ký tự.");

        RuleFor(x => x.DenNgay)
            .Must((q, den) => !q.TuNgay.HasValue || !den.HasValue || den.Value >= q.TuNgay.Value)
            .WithMessage("Đến ngày phải lớn hơn hoặc bằng từ ngày.");
    }
}
