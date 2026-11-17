using FluentValidation;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Validators;

public class TaoBaiTuyenDungRequestValidator : AbstractValidator<TaoBaiTuyenDungRequest>
{
    public TaoBaiTuyenDungRequestValidator()
    {
        RuleFor(x => x.MaDot).NotEmpty().WithMessage("Đợt thực tập không được để trống.");

        RuleFor(x => x.TenViTri).NotEmpty().WithMessage("Tên vị trí không được để trống.")
            .MaximumLength(150).WithMessage("Tên vị trí tối đa 150 ký tự.");

        RuleFor(x => x.SoLuong)
            .GreaterThan(0).WithMessage("Số lượng tuyển phải lớn hơn 0.")
            .LessThanOrEqualTo(500).WithMessage("Số lượng tuyển tối đa 500.");

        RuleFor(x => x.MoTaCongViec).MaximumLength(1000).WithMessage("Mô tả công việc tối đa 1000 ký tự.");
        RuleFor(x => x.YeuCauChung).MaximumLength(1000).WithMessage("Yêu cầu chung tối đa 1000 ký tự.");

        RuleFor(x => x.HanNopUngTuyen)
            .Must(h => !h.HasValue || h.Value >= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Hạn nộp ứng tuyển không được ở quá khứ.")
            .OverridePropertyName("hanNopUngTuyen");

        RuleFor(x => x.SoNamKinhNghiemToiThieu)
            .InclusiveBetween((short)0, (short)30).WithMessage("Số năm kinh nghiệm tối thiểu phải trong khoảng 0–30.")
            .When(x => x.SoNamKinhNghiemToiThieu.HasValue);

        // Không cho khai trùng một kỹ năng hai lần
        RuleFor(x => x.YeuCauKyNangs)
            .Must(list => list.Select(k => k.MaDanhMucKyNang).Distinct().Count() == list.Count)
            .WithMessage("Danh sách yêu cầu kỹ năng bị trùng.")
            .OverridePropertyName("yeuCauKyNangs");

        RuleForEach(x => x.YeuCauKyNangs).ChildRules(k =>
        {
            k.RuleFor(x => x.MaDanhMucKyNang).NotEmpty().WithMessage("Mã danh mục kỹ năng không được để trống.");
            k.RuleFor(x => x.MucDoToiThieu)
                .InclusiveBetween((short)1, (short)5).WithMessage("Mức độ tối thiểu phải trong khoảng 1–5.")
                .When(x => x.MucDoToiThieu.HasValue);
        });

        RuleForEach(x => x.YeuCauNgoaiNgus).ChildRules(n =>
        {
            n.RuleFor(x => x.NgonNgu).NotEmpty().WithMessage("Ngôn ngữ không được để trống.");
            n.RuleFor(x => x.DiemToiThieu)
                .InclusiveBetween(0m, 100m).WithMessage("Điểm ngoại ngữ tối thiểu phải trong khoảng 0–100.")
                .When(x => x.DiemToiThieu.HasValue);
        });
    }
}

public class SuaBaiTuyenDungRequestValidator : AbstractValidator<SuaBaiTuyenDungRequest>
{
    public SuaBaiTuyenDungRequestValidator()
    {
        Include(new TaoBaiTuyenDungRequestValidator());
    }
}

public class TraVeBaiTuyenDungRequestValidator : AbstractValidator<TraVeBaiTuyenDungRequest>
{
    public TraVeBaiTuyenDungRequestValidator()
    {
        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Lý do trả về không được để trống.")
            .MaximumLength(500).WithMessage("Lý do trả về tối đa 500 ký tự.");
    }
}
