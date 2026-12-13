using FluentValidation;
using Ojt.Application.Recruitment.Dtos;
using Ojt.Domain.Constants;

namespace Ojt.Application.Recruitment.Validators;

public class TaoDotOjtRequestValidator : AbstractValidator<TaoDotOjtRequest>
{
    public TaoDotOjtRequestValidator()
    {
        // TenDot trống được phép khi tạo (service tự sinh từ học phần liên kết).
        RuleFor(x => x.TenDot)
            .MaximumLength(100).WithMessage("Tên đợt tối đa 100 ký tự.");

        RuleFor(x => x.HocKy).NotEmpty().WithMessage("Học kỳ không được để trống.")
            .MaximumLength(10).WithMessage("Học kỳ tối đa 10 ký tự.");

        RuleFor(x => x.NamHoc).NotEmpty().WithMessage("Năm học không được để trống.")
            .MaximumLength(10).WithMessage("Năm học tối đa 10 ký tự.");

        RuleFor(x => x.NgayBatDau).NotEmpty().WithMessage("Ngày bắt đầu không được để trống.");

        // NgayKetThuc trống khi tạo → service mặc định +5 tháng; có nhập thì phải sau ngày bắt đầu.
        RuleFor(x => x.NgayKetThuc)
            .Must((x, ketThuc) => !ketThuc.HasValue || ketThuc.Value > x.NgayBatDau)
            .WithMessage("Ngày kết thúc phải sau ngày bắt đầu.")
            .OverridePropertyName("ngayKetThuc");

        RuleForEach(x => x.ThanhPhanDiem!)
            .SetValidator(new ThanhPhanDiemItemRequestValidator())
            .When(x => x.ThanhPhanDiem is { Count: > 0 });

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

public class ThanhPhanDiemItemRequestValidator : AbstractValidator<ThanhPhanDiemItemRequest>
{
    public ThanhPhanDiemItemRequestValidator()
    {
        RuleFor(x => x.TenThanhPhan).NotEmpty().WithMessage("Tên thành phần điểm không được để trống.")
            .MaximumLength(150).WithMessage("Tên thành phần điểm tối đa 150 ký tự.");
        RuleFor(x => x.LoaiNguoiCham).NotEmpty().WithMessage("Loại người chấm không được để trống.")
            .Must(v => LoaiNguoiChamDiem.HopLe(v))
            .WithMessage("Loại người chấm phải là DoanhNghiep, GiangVienHD, HoiDong hoặc TruongBoMon.");
        RuleFor(x => x.TrongSo).InclusiveBetween(1, 100)
            .WithMessage("Trọng số thành phần điểm phải trong khoảng 1–100.");
    }
}

public class LuuThanhPhanDiemRequestValidator : AbstractValidator<LuuThanhPhanDiemRequest>
{
    public LuuThanhPhanDiemRequestValidator()
    {
        RuleFor(x => x.ThanhPhanDiem).NotEmpty().WithMessage("Danh sách thành phần điểm không được để trống.");
        RuleForEach(x => x.ThanhPhanDiem).SetValidator(new ThanhPhanDiemItemRequestValidator());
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
