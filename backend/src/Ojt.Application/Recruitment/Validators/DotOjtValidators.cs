using FluentValidation;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Validators;

public class TaoDotOjtRequestValidator : AbstractValidator<TaoDotOjtRequest>
{
    public TaoDotOjtRequestValidator()
    {
        RuleFor(x => x.TenDot).NotEmpty().WithMessage("Tên đợt không được để trống.")
            .MaximumLength(100).WithMessage("Tên đợt tối đa 100 ký tự.");

        RuleFor(x => x.HocKy).NotEmpty().WithMessage("Học kỳ không được để trống.")
            .MaximumLength(10).WithMessage("Học kỳ tối đa 10 ký tự.");

        RuleFor(x => x.NamHoc).NotEmpty().WithMessage("Năm học không được để trống.")
            .MaximumLength(10).WithMessage("Năm học tối đa 10 ký tự.");

        RuleFor(x => x.NgayBatDau).NotEmpty().WithMessage("Ngày bắt đầu không được để trống.");
        RuleFor(x => x.NgayKetThuc).NotEmpty().WithMessage("Ngày kết thúc không được để trống.");

        RuleFor(x => x.NgayKetThuc)
            .Must((x, ketThuc) => ketThuc > x.NgayBatDau)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu.")
            .OverridePropertyName("ngayKetThuc");

        // Sinh viên có đúng 1 tháng kể từ ngày bắt đầu đợt để ứng tuyển và chốt vị trí.
        // Bỏ trống thì service tự điền ngày bắt đầu + 1 tháng.
        RuleFor(x => x.HanUngTuyen)
            .Must((x, han) => !han.HasValue
                              || (han.Value >= x.NgayBatDau && han.Value <= x.NgayBatDau.AddMonths(1)))
            .WithMessage("Hạn ứng tuyển phải nằm trong vòng 1 tháng kể từ ngày bắt đầu đợt.")
            .OverridePropertyName("hanUngTuyen");

        RuleFor(x => x.NgayChotDanhSach)
            .Must((x, ngay) => !ngay.HasValue
                               || !x.HanUngTuyen.HasValue
                               || ngay.Value >= x.HanUngTuyen.Value)
            .WithMessage("Ngày chốt danh sách phải sau hoặc bằng hạn ứng tuyển.")
            .OverridePropertyName("ngayChotDanhSach");

        RuleFor(x => x)
            .Must(x => x.TrongSoDiemDoanhNghiep + x.TrongSoGiangVien == 100)
            .WithMessage("Tổng trọng số điểm doanh nghiệp + giảng viên phải bằng 100.")
            .OverridePropertyName("trongSoDiemDoanhNghiep");

        RuleFor(x => x.TrongSoDiemDoanhNghiep)
            .InclusiveBetween((short)0, (short)100).WithMessage("Trọng số điểm doanh nghiệp phải trong khoảng 0–100.");

        RuleFor(x => x.GhiChu).MaximumLength(500).WithMessage("Ghi chú tối đa 500 ký tự.");
    }
}

public class SuaDotOjtRequestValidator : AbstractValidator<SuaDotOjtRequest>
{
    public SuaDotOjtRequestValidator()
    {
        Include(new TaoDotOjtRequestValidator());
    }
}

public class DoiTrangThaiDotRequestValidator : AbstractValidator<DoiTrangThaiDotRequest>
{
    public DoiTrangThaiDotRequestValidator()
    {
        RuleFor(x => x.TrangThai).NotEmpty().WithMessage("Trạng thái không được để trống.")
            .Must(t => TrangThaiDotOjt.TatCa.Contains(t)).WithMessage("Trạng thái đợt không hợp lệ.");
    }
}
